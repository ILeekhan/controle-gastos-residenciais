using Backend.Data;
using Backend.Dtos;
using Backend.Services;
using Backend.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Backend.Controllers;

/// <summary>
/// Cadastro, login (e-mail/senha, Google, Microsoft) e verificação em duas etapas.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    public const string PoliticaLimite = "auth";

    private readonly IAuthService _auth;
    private readonly TokenService _tokens;
    private readonly AppDbContext _db;

    public AuthController(IAuthService auth, TokenService tokens, AppDbContext db)
    {
        _auth = auth;
        _tokens = tokens;
        _db = db;
    }

    /// <summary>Quando o login é concluído, o token vai para o cookie httpOnly (nunca para o corpo da resposta).</summary>
    private AuthResponse Concluir(AuthResponse resposta)
    {
        if (resposta.Token != null && resposta.ExpiraEm != null)
            CookieSessao.Gravar(HttpContext, resposta.Token, resposta.ExpiraEm.Value);
        return resposta;
    }

    /// <summary>Após mudanças que invalidam sessões (2FA), reemite a sessão do dispositivo atual.</summary>
    private async Task RenovarSessaoAtualAsync()
    {
        var usuario = await _db.Usuarios.FindAsync(User.ObterUsuarioId());
        if (usuario == null) return;
        var (token, expira) = _tokens.GerarTokenAcesso(usuario);
        CookieSessao.Gravar(HttpContext, token, expira);
    }

    /// <summary>Cria uma conta com e-mail e senha (somente maiores de 18 anos).</summary>
    [HttpPost("registrar")]
    [EnableRateLimiting(PoliticaLimite)]
    public async Task<ActionResult<AuthResponse>> Registrar([FromBody] RegistroRequest req) =>
        Ok(Concluir(await _auth.RegistrarAsync(req)));

    [HttpPost("login")]
    [EnableRateLimiting(PoliticaLimite)]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest req) =>
        Ok(Concluir(await _auth.LoginAsync(req)));

    /// <summary>Login/cadastro com Google ou Microsoft (Hotmail/Outlook) a partir do ID token do provedor.</summary>
    [HttpPost("social")]
    [EnableRateLimiting(PoliticaLimite)]
    public async Task<ActionResult<AuthResponse>> LoginSocial([FromBody] LoginSocialRequest req, CancellationToken ct) =>
        Ok(Concluir(await _auth.LoginSocialAsync(req, ct)));

    /// <summary>Conclui o cadastro de uma conta social nova informando CPF, RG, telefone e nascimento.</summary>
    [HttpPost("social/completar")]
    [EnableRateLimiting(PoliticaLimite)]
    public async Task<ActionResult<AuthResponse>> CompletarCadastroSocial([FromBody] CompletarCadastroSocialRequest req) =>
        Ok(Concluir(await _auth.CompletarCadastroSocialAsync(req)));

    /// <summary>Segunda etapa do login: código do aplicativo autenticador ou código de recuperação.</summary>
    [HttpPost("2fa/verificar")]
    [EnableRateLimiting(PoliticaLimite)]
    public async Task<ActionResult<AuthResponse>> VerificarDoisFatores([FromBody] VerificarDoisFatoresRequest req) =>
        Ok(Concluir(await _auth.VerificarDoisFatoresAsync(req)));

    /// <summary>Gera um novo segredo e o link otpauth:// (QR Code) para o aplicativo autenticador.</summary>
    [Authorize]
    [HttpPost("2fa/configurar")]
    public async Task<ActionResult<ConfigurarDoisFatoresResponse>> ConfigurarDoisFatores() =>
        Ok(await _auth.ConfigurarDoisFatoresAsync(User.ObterUsuarioId()));

    /// <summary>Confirma o primeiro código e ativa a verificação em duas etapas. Retorna os códigos de recuperação.</summary>
    [Authorize]
    [HttpPost("2fa/ativar")]
    [EnableRateLimiting(PoliticaLimite)]
    public async Task<ActionResult<CodigosRecuperacaoResponse>> AtivarDoisFatores([FromBody] CodigoRequest req)
    {
        var codigos = await _auth.AtivarDoisFatoresAsync(User.ObterUsuarioId(), req.Codigo);
        await RenovarSessaoAtualAsync();
        return Ok(codigos);
    }

    [Authorize]
    [HttpPost("2fa/desativar")]
    [EnableRateLimiting(PoliticaLimite)]
    public async Task<IActionResult> DesativarDoisFatores([FromBody] DesativarDoisFatoresRequest req)
    {
        await _auth.DesativarDoisFatoresAsync(User.ObterUsuarioId(), req.Codigo);
        await RenovarSessaoAtualAsync();
        return NoContent();
    }

    /// <summary>
    /// Sessão atual: devolve o usuário logado ou { usuario: null }. Usado pelo frontend ao abrir a página
    /// (o cookie httpOnly não pode ser lido por JavaScript, então é a API quem informa se há sessão).
    /// </summary>
    [HttpGet("sessao")]
    public async Task<IActionResult> Sessao()
    {
        if (User.Identity?.IsAuthenticated != true) return Ok(new { usuario = (object?)null });
        var usuario = await _db.Usuarios.FindAsync(User.ObterUsuarioId());
        return Ok(new { usuario = usuario?.ParaResposta() });
    }

    /// <summary>Encerra a sessão deste navegador (apaga o cookie).</summary>
    [HttpPost("sair")]
    public IActionResult Sair()
    {
        CookieSessao.Remover(HttpContext);
        return NoContent();
    }

    /// <summary>Invalida as sessões de TODOS os dispositivos (ex.: celular perdido, computador compartilhado).</summary>
    [Authorize]
    [HttpPost("sair-todos")]
    public async Task<IActionResult> SairDeTodos()
    {
        var usuario = await _db.Usuarios.FindAsync(User.ObterUsuarioId());
        if (usuario != null)
        {
            usuario.VersaoSessao++;
            await _db.SaveChangesAsync();
        }
        CookieSessao.Remover(HttpContext);
        return NoContent();
    }
}
