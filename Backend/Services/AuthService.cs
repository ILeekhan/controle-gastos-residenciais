using System.Security.Cryptography;
using System.Text;
using Backend.Data;
using Backend.Dtos;
using Backend.Models;
using Backend.Utils;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services;

public interface IAuthService
{
    Task<AuthResponse> RegistrarAsync(RegistroRequest req);
    Task<AuthResponse> LoginAsync(LoginRequest req);
    Task<AuthResponse> LoginSocialAsync(LoginSocialRequest req, CancellationToken ct);
    Task<AuthResponse> CompletarCadastroSocialAsync(CompletarCadastroSocialRequest req);
    Task<AuthResponse> VerificarDoisFatoresAsync(VerificarDoisFatoresRequest req);
    Task<ConfigurarDoisFatoresResponse> ConfigurarDoisFatoresAsync(int usuarioId);
    Task<CodigosRecuperacaoResponse> AtivarDoisFatoresAsync(int usuarioId, string? codigo);
    Task DesativarDoisFatoresAsync(int usuarioId, string? codigo);
    Task AlterarSenhaAsync(int usuarioId, AlterarSenhaRequest req);
}

public class AuthService : IAuthService
{
    private const int MaxTentativas = 5;
    private static readonly TimeSpan TempoBloqueio = TimeSpan.FromMinutes(15);
    private const string NomeEmissorTotp = "Controle de Gastos";

    private readonly AppDbContext _db;
    private readonly TokenService _tokens;
    private readonly IValidadorTokenSocial _validadorSocial;
    private readonly IPasswordHasher<Usuario> _hasher;
    private readonly TimeProvider _relogio;
    private readonly ProtecaoDados _protecao;

    /// <summary>Mensagem única para e-mail ou CPF já cadastrados: não revela qual dos dois existe.</summary>
    private const string MensagemDadosEmUso =
        "Não foi possível criar a conta com estes dados. Se você já possui cadastro, faça login.";

    public AuthService(AppDbContext db, TokenService tokens, IValidadorTokenSocial validadorSocial,
        IPasswordHasher<Usuario> hasher, TimeProvider relogio, ProtecaoDados protecao)
    {
        _protecao = protecao;
        _db = db;
        _tokens = tokens;
        _validadorSocial = validadorSocial;
        _hasher = hasher;
        _relogio = relogio;
    }

    // ------------------------------------------------------------------ Cadastro / login

    public async Task<AuthResponse> RegistrarAsync(RegistroRequest req)
    {
        var email = (req.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (!Validadores.EmailValido(email))
            throw new RegraNegocioException("Informe um e-mail válido.");

        var erroSenha = Validadores.ValidarSenha(req.Senha);
        if (erroSenha != null) throw new RegraNegocioException(erroSenha);
        if (req.Senha != req.ConfirmacaoSenha)
            throw new RegraNegocioException("A confirmação de senha não confere.");

        var usuario = await MontarUsuarioAsync(req.NomeCompleto, email, req.Cpf, req.Rg, req.Telefone, req.DataNascimento);
        usuario.SenhaHash = _hasher.HashPassword(usuario, req.Senha!);

        await SalvarNovoUsuarioAsync(usuario);
        return GerarRespostaLogin(usuario);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest req)
    {
        var email = (req.Email ?? string.Empty).Trim().ToLowerInvariant();
        var senha = req.Senha ?? string.Empty;
        var usuario = await _db.Usuarios.FirstOrDefaultAsync(u => u.Email == email);

        if (usuario == null || usuario.SenhaHash == null)
        {
            // Calcula um hash mesmo assim para não revelar, pelo tempo de resposta, se o e-mail existe
            // Mesma mensagem para e-mail inexistente e conta só social: não revela quais e-mails têm conta
            _hasher.HashPassword(new Usuario(), senha);
            throw new RegraNegocioException("E-mail ou senha incorretos.", StatusCodes.Status401Unauthorized);
        }

        GarantirNaoBloqueado(usuario);

        var resultado = _hasher.VerifyHashedPassword(usuario, usuario.SenhaHash, senha);
        if (resultado == PasswordVerificationResult.Failed)
        {
            await RegistrarFalhaAsync(usuario);
            throw new RegraNegocioException("E-mail ou senha incorretos.", StatusCodes.Status401Unauthorized);
        }
        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
            usuario.SenhaHash = _hasher.HashPassword(usuario, senha);

        usuario.TentativasFalhas = 0;
        await _db.SaveChangesAsync();
        return GerarRespostaLogin(usuario);
    }

    public async Task<AuthResponse> LoginSocialAsync(LoginSocialRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Provedor) || string.IsNullOrWhiteSpace(req.IdToken))
            throw new RegraNegocioException("Dados de login social incompletos.");

        var identidade = await _validadorSocial.ValidarAsync(req.Provedor, req.IdToken, ct);

        // 1) Conta já vinculada a este provedor
        var usuario = identidade.Provedor == ValidadorTokenSocial.Google
            ? await _db.Usuarios.FirstOrDefaultAsync(u => u.GoogleId == identidade.Id, ct)
            : await _db.Usuarios.FirstOrDefaultAsync(u => u.MicrosoftId == identidade.Id, ct);

        // 2) Conta existente com o mesmo e-mail: vincula somente se o provedor garante o e-mail
        if (usuario == null)
        {
            usuario = await _db.Usuarios.FirstOrDefaultAsync(u => u.Email == identidade.Email, ct);
            if (usuario != null)
            {
                if (!identidade.EmailConfiavel)
                    throw new RegraNegocioException(
                        "Já existe uma conta com este e-mail. Entre com e-mail e senha.", StatusCodes.Status409Conflict);
                Vincular(usuario, identidade);
                await _db.SaveChangesAsync(ct);
            }
        }

        if (usuario != null)
        {
            GarantirNaoBloqueado(usuario);
            return GerarRespostaLogin(usuario);
        }

        // 3) Conta nova: os dados obrigatórios (CPF, RG, telefone, nascimento) ainda precisam ser informados
        return new AuthResponse
        {
            RequerCadastro = true,
            TokenCadastro = _tokens.GerarTokenCadastroSocial(identidade),
            NomeSugerido = identidade.Nome,
            EmailSocial = identidade.Email,
        };
    }

    public async Task<AuthResponse> CompletarCadastroSocialAsync(CompletarCadastroSocialRequest req)
    {
        var principal = _tokens.Validar(req.TokenCadastro, TokenService.AudienciaCadastroSocial)
            ?? throw new RegraNegocioException("O tempo para concluir o cadastro expirou. Faça o login social novamente.",
                StatusCodes.Status401Unauthorized);

        var identidade = new IdentidadeSocial(
            principal.FindFirst(TokenService.ClaimProvedor)!.Value,
            principal.FindFirst(TokenService.ClaimProvedorId)!.Value,
            principal.FindFirst("email")!.Value,
            principal.FindFirst("name")?.Value,
            EmailConfiavel: false);

        var nome = string.IsNullOrWhiteSpace(req.NomeCompleto) ? identidade.Nome : req.NomeCompleto;
        var usuario = await MontarUsuarioAsync(nome, identidade.Email, req.Cpf, req.Rg, req.Telefone, req.DataNascimento);
        Vincular(usuario, identidade);

        await SalvarNovoUsuarioAsync(usuario);
        return GerarRespostaLogin(usuario);
    }

    // ------------------------------------------------------------------ Dois fatores

    public async Task<AuthResponse> VerificarDoisFatoresAsync(VerificarDoisFatoresRequest req)
    {
        var principal = _tokens.Validar(req.TokenTemporario, TokenService.AudienciaDoisFatores)
            ?? throw new RegraNegocioException("A sessão de verificação expirou. Faça login novamente.",
                StatusCodes.Status401Unauthorized);

        var usuario = await ObterUsuarioAsync(int.Parse(principal.FindFirst("sub")!.Value));
        // Token emitido antes de uma troca de senha/2FA não vale mais
        if (principal.FindFirst(TokenService.ClaimVersaoSessao)?.Value != usuario.VersaoSessao.ToString())
            throw new RegraNegocioException("A sessão de verificação expirou. Faça login novamente.",
                StatusCodes.Status401Unauthorized);
        if (!usuario.DoisFatoresAtivo)
            throw new RegraNegocioException("A verificação em duas etapas não está ativa.", StatusCodes.Status401Unauthorized);

        GarantirNaoBloqueado(usuario);

        if (!ConferirCodigoOuRecuperacao(usuario, req.Codigo))
        {
            await RegistrarFalhaAsync(usuario);
            throw new RegraNegocioException("Código de verificação inválido.", StatusCodes.Status401Unauthorized);
        }

        usuario.TentativasFalhas = 0;
        await _db.SaveChangesAsync();
        return RespostaComToken(usuario);
    }

    public async Task<ConfigurarDoisFatoresResponse> ConfigurarDoisFatoresAsync(int usuarioId)
    {
        var usuario = await ObterUsuarioAsync(usuarioId);
        if (usuario.DoisFatoresAtivo)
            throw new RegraNegocioException("A verificação em duas etapas já está ativa.");

        usuario.DoisFatoresSegredoPendente = Totp.GerarSegredo();
        await _db.SaveChangesAsync();

        return new ConfigurarDoisFatoresResponse(
            usuario.DoisFatoresSegredoPendente,
            Totp.MontarUriOtpAuth(NomeEmissorTotp, usuario.Email, usuario.DoisFatoresSegredoPendente));
    }

    public async Task<CodigosRecuperacaoResponse> AtivarDoisFatoresAsync(int usuarioId, string? codigo)
    {
        var usuario = await ObterUsuarioAsync(usuarioId);
        if (usuario.DoisFatoresAtivo)
            throw new RegraNegocioException("A verificação em duas etapas já está ativa.");
        if (usuario.DoisFatoresSegredoPendente == null)
            throw new RegraNegocioException("Gere o QR Code antes de confirmar o código.");

        var passo = Totp.Verificar(usuario.DoisFatoresSegredoPendente, codigo, 0, _relogio.GetUtcNow());
        if (passo == null)
            throw new RegraNegocioException("Código inválido. Confira o horário do celular e tente novamente.");

        var codigos = GerarCodigosRecuperacao();
        usuario.DoisFatoresSegredo = usuario.DoisFatoresSegredoPendente;
        usuario.DoisFatoresSegredoPendente = null;
        usuario.DoisFatoresUltimoPasso = passo.Value;
        usuario.DoisFatoresAtivo = true;
        usuario.CodigosRecuperacao = string.Join(';', codigos.Select(HashCodigoRecuperacao));
        usuario.VersaoSessao++; // encerra sessões abertas em outros dispositivos
        await _db.SaveChangesAsync();

        return new CodigosRecuperacaoResponse(codigos);
    }

    public async Task DesativarDoisFatoresAsync(int usuarioId, string? codigo)
    {
        var usuario = await ObterUsuarioAsync(usuarioId);
        if (!usuario.DoisFatoresAtivo)
            throw new RegraNegocioException("A verificação em duas etapas não está ativa.");

        GarantirNaoBloqueado(usuario);
        if (!ConferirCodigoOuRecuperacao(usuario, codigo))
        {
            await RegistrarFalhaAsync(usuario);
            throw new RegraNegocioException("Código de verificação inválido.");
        }

        usuario.DoisFatoresAtivo = false;
        usuario.DoisFatoresSegredo = null;
        usuario.DoisFatoresSegredoPendente = null;
        usuario.CodigosRecuperacao = null;
        usuario.DoisFatoresUltimoPasso = 0;
        usuario.TentativasFalhas = 0;
        usuario.VersaoSessao++;
        await _db.SaveChangesAsync();
    }

    public async Task AlterarSenhaAsync(int usuarioId, AlterarSenhaRequest req)
    {
        var usuario = await ObterUsuarioAsync(usuarioId);

        // Contas criadas por login social podem definir uma senha sem informar a atual
        if (usuario.SenhaHash != null &&
            _hasher.VerifyHashedPassword(usuario, usuario.SenhaHash, req.SenhaAtual ?? string.Empty) == PasswordVerificationResult.Failed)
            throw new RegraNegocioException("A senha atual está incorreta.");

        var erro = Validadores.ValidarSenha(req.NovaSenha);
        if (erro != null) throw new RegraNegocioException(erro);
        if (req.NovaSenha != req.ConfirmacaoSenha)
            throw new RegraNegocioException("A confirmação de senha não confere.");

        usuario.SenhaHash = _hasher.HashPassword(usuario, req.NovaSenha!);
        usuario.VersaoSessao++; // senha trocada: todas as sessões antigas deixam de valer
        usuario.TentativasFalhas = 0;
        usuario.BloqueadoAte = null;
        await _db.SaveChangesAsync();
    }

    // ------------------------------------------------------------------ Auxiliares

    private async Task<Usuario> MontarUsuarioAsync(string? nome, string email, string? cpf, string? rg,
        string? telefone, DateOnly? nascimento)
    {
        nome = (nome ?? string.Empty).Trim();
        if (nome.Length < 3 || nome.Length > 120 || !nome.Contains(' '))
            throw new RegraNegocioException("Informe o nome completo (nome e sobrenome).");

        if (!Validadores.CpfValido(cpf)) throw new RegraNegocioException("CPF inválido.");
        if (!Validadores.RgValido(rg)) throw new RegraNegocioException("RG inválido.");
        if (!Validadores.TelefoneValido(telefone))
            throw new RegraNegocioException("Telefone inválido. Informe DDD + número, ex.: (11) 91234-5678.");

        var erroIdade = Validadores.ValidarNascimentoConta(nascimento);
        if (erroIdade != null) throw new RegraNegocioException(erroIdade);

        var cpfDigitos = Validadores.SomenteDigitos(cpf);
        var cpfHash = _protecao.HashPesquisa(cpfDigitos);
        if (await _db.Usuarios.AnyAsync(u => u.Email == email || u.CpfHash == cpfHash))
            throw new RegraNegocioException(MensagemDadosEmUso, StatusCodes.Status409Conflict);

        return new Usuario
        {
            NomeCompleto = nome,
            Email = email,
            Cpf = cpfDigitos,
            CpfHash = cpfHash,
            Rg = Validadores.NormalizarRg(rg),
            Telefone = Validadores.NormalizarTelefone(telefone),
            DataNascimento = nascimento!.Value,
        };
    }

    private async Task SalvarNovoUsuarioAsync(Usuario usuario)
    {
        _db.Usuarios.Add(usuario);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Corrida entre dois cadastros simultâneos com o mesmo e-mail/CPF/conta social (índices únicos)
            throw new RegraNegocioException(MensagemDadosEmUso, StatusCodes.Status409Conflict);
        }
    }

    private static void Vincular(Usuario usuario, IdentidadeSocial identidade)
    {
        if (identidade.Provedor == ValidadorTokenSocial.Google) usuario.GoogleId = identidade.Id;
        else usuario.MicrosoftId = identidade.Id;
    }

    private AuthResponse GerarRespostaLogin(Usuario usuario) =>
        GarantirNaoBloqueadoPorAdmin(usuario).DoisFatoresAtivo
            ? new AuthResponse { RequerDoisFatores = true, TokenTemporario = _tokens.GerarTokenDoisFatores(usuario) }
            : RespostaComToken(usuario);

    /// <summary>Chamado só após a senha/conta social estar confirmada: não revela a terceiros que a conta existe.</summary>
    private static Usuario GarantirNaoBloqueadoPorAdmin(Usuario usuario) =>
        usuario.Bloqueado
            ? throw new RegraNegocioException("Esta conta está bloqueada. Entre em contato com o administrador.",
                StatusCodes.Status403Forbidden)
            : usuario;

    private AuthResponse RespostaComToken(Usuario usuario)
    {
        GarantirNaoBloqueadoPorAdmin(usuario);
        var (token, expira) = _tokens.GerarTokenAcesso(usuario);
        return new AuthResponse { Token = token, ExpiraEm = expira, Usuario = usuario.ParaResposta() };
    }

    private async Task<Usuario> ObterUsuarioAsync(int id) =>
        await _db.Usuarios.FindAsync(id)
        ?? throw new RegraNegocioException("Usuário não encontrado.", StatusCodes.Status401Unauthorized);

    private void GarantirNaoBloqueado(Usuario usuario)
    {
        if (usuario.BloqueadoAte is { } ate && ate > _relogio.GetUtcNow().UtcDateTime)
            throw new RegraNegocioException(
                "Muitas tentativas incorretas. Tente novamente em alguns minutos.", StatusCodes.Status429TooManyRequests);
    }

    private async Task RegistrarFalhaAsync(Usuario usuario)
    {
        usuario.TentativasFalhas++;
        if (usuario.TentativasFalhas >= MaxTentativas)
        {
            usuario.BloqueadoAte = _relogio.GetUtcNow().UtcDateTime.Add(TempoBloqueio);
            usuario.TentativasFalhas = 0;
        }
        await _db.SaveChangesAsync();
    }

    /// <summary>Aceita o código de 6 dígitos do aplicativo ou um código de recuperação (uso único).</summary>
    private bool ConferirCodigoOuRecuperacao(Usuario usuario, string? codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo) || usuario.DoisFatoresSegredo == null) return false;

        var passo = Totp.Verificar(usuario.DoisFatoresSegredo, codigo, usuario.DoisFatoresUltimoPasso, _relogio.GetUtcNow());
        if (passo != null)
        {
            usuario.DoisFatoresUltimoPasso = passo.Value;
            return true;
        }

        var hash = HashCodigoRecuperacao(codigo);
        var restantes = (usuario.CodigosRecuperacao ?? string.Empty)
            .Split(';', StringSplitOptions.RemoveEmptyEntries).ToList();
        var indice = restantes.FindIndex(h =>
            CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(h), Encoding.ASCII.GetBytes(hash)));
        if (indice < 0) return false;

        restantes.RemoveAt(indice);
        usuario.CodigosRecuperacao = string.Join(';', restantes);
        return true;
    }

    private static List<string> GerarCodigosRecuperacao()
    {
        const string alfabeto = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // sem caracteres ambíguos (0/O, 1/I)
        return Enumerable.Range(0, 8).Select(_ =>
        {
            var c = RandomNumberGenerator.GetString(alfabeto, 10);
            return $"{c[..5]}-{c[5..]}";
        }).ToList();
    }

    private static string HashCodigoRecuperacao(string codigo)
    {
        var normalizado = new string(codigo.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalizado)));
    }
}
