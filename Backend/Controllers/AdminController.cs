using Backend.Data;
using Backend.Models;
using Backend.Services;
using Backend.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Controllers;

/// <summary>
/// Painel do administrador geral. Exige perfil Administrador COM verificação em duas etapas ativa.
/// Por privacidade (LGPD), o administrador gerencia CONTAS, mas não vê as pessoas e transações de outros usuários,
/// e os documentos aparecem mascarados. Toda ação fica registrada na auditoria.
/// </summary>
[ApiController]
[Authorize(Policy = Perfis.PoliticaAdmin)]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ProtecaoDados _protecao;
    private readonly IFotoPerfilService _fotos;

    public AdminController(AppDbContext db, ProtecaoDados protecao, IFotoPerfilService fotos)
    {
        _db = db;
        _protecao = protecao;
        _fotos = fotos;
    }

    /// <summary>Números gerais do sistema.</summary>
    [HttpGet("resumo")]
    public async Task<IActionResult> Resumo() => Ok(new
    {
        usuarios = await _db.Usuarios.CountAsync(),
        administradores = await _db.Usuarios.CountAsync(u => u.Perfil == Perfis.Administrador),
        bloqueados = await _db.Usuarios.CountAsync(u => u.Bloqueado),
        comDoisFatores = await _db.Usuarios.CountAsync(u => u.DoisFatoresAtivo),
        pessoas = await _db.Pessoas.CountAsync(),
        transacoes = await _db.Transacoes.CountAsync(),
    });

    /// <summary>Lista contas. A busca aceita nome, e-mail ou CPF completo (11 dígitos, comparado pelo hash).</summary>
    [HttpGet("usuarios")]
    public async Task<IActionResult> ListarUsuarios([FromQuery] string? busca, [FromQuery] int pagina = 1)
    {
        const int porPagina = 25;
        pagina = Math.Max(1, pagina);
        var consulta = _db.Usuarios.AsNoTracking().AsQueryable();

        busca = busca?.Trim();
        if (!string.IsNullOrEmpty(busca))
        {
            var digitos = Validadores.SomenteDigitos(busca);
            if (digitos.Length == 11 && Validadores.CpfValido(digitos))
            {
                var hash = _protecao.HashPesquisa(digitos);
                consulta = consulta.Where(u => u.CpfHash == hash);
            }
            else
            {
                var termo = $"%{busca.ToLowerInvariant()}%";
                consulta = consulta.Where(u => EF.Functions.Like(u.Email, termo) || EF.Functions.Like(u.NomeCompleto, termo));
            }
        }

        var total = await consulta.CountAsync();
        var usuarios = await consulta
            .OrderBy(u => u.NomeCompleto)
            .Skip((pagina - 1) * porPagina).Take(porPagina)
            .Select(u => new
            {
                u.Id, u.NomeCompleto, u.Email, u.Cpf, u.Perfil, u.Bloqueado, u.DoisFatoresAtivo, u.CriadoEm,
                Google = u.GoogleId != null, Microsoft = u.MicrosoftId != null,
                Pessoas = u.Pessoas.Count,
            })
            .ToListAsync();

        return Ok(new
        {
            total,
            pagina,
            porPagina,
            usuarios = usuarios.Select(u => new
            {
                u.Id, u.NomeCompleto, u.Email,
                cpf = ProtecaoDados.MascararCpf(u.Cpf),
                administrador = u.Perfil == Perfis.Administrador,
                u.Bloqueado, u.DoisFatoresAtivo, u.CriadoEm, u.Google, u.Microsoft, u.Pessoas,
            }),
        });
    }

    /// <summary>Impede a entrada do usuário e encerra imediatamente todas as sessões dele.</summary>
    [HttpPost("usuarios/{id:int}/bloquear")]
    public Task<IActionResult> Bloquear(int id) => Executar(id, "bloquear", u =>
    {
        u.Bloqueado = true;
        u.VersaoSessao++;
    });

    [HttpPost("usuarios/{id:int}/desbloquear")]
    public Task<IActionResult> Desbloquear(int id) => Executar(id, "desbloquear", u =>
    {
        u.Bloqueado = false;
        u.TentativasFalhas = 0;
        u.BloqueadoAte = null;
    }, permitirSiMesmo: true);

    [HttpPost("usuarios/{id:int}/promover")]
    public Task<IActionResult> Promover(int id) => Executar(id, "promover", u => u.Perfil = Perfis.Administrador);

    [HttpPost("usuarios/{id:int}/rebaixar")]
    public Task<IActionResult> Rebaixar(int id) => Executar(id, "rebaixar", u => u.Perfil = Perfis.Usuario);

    /// <summary>Para quem perdeu o celular E os códigos de recuperação. Confirme a identidade antes!</summary>
    [HttpPost("usuarios/{id:int}/resetar-2fa")]
    public Task<IActionResult> ResetarDoisFatores(int id) => Executar(id, "resetar-2fa", u =>
    {
        u.DoisFatoresAtivo = false;
        u.DoisFatoresSegredo = null;
        u.DoisFatoresSegredoPendente = null;
        u.CodigosRecuperacao = null;
        u.DoisFatoresUltimoPasso = 0;
        u.VersaoSessao++;
    });

    /// <summary>Exclui a conta e todos os dados dela (pessoas, transações e foto).</summary>
    [HttpDelete("usuarios/{id:int}")]
    public async Task<IActionResult> Excluir(int id)
    {
        var (admin, alvo, erro) = await CarregarAsync(id, permitirSiMesmo: false);
        if (erro != null) return erro;

        var foto = alvo!.FotoPerfil;
        Auditar(admin!, "excluir", alvo);
        _db.Usuarios.Remove(alvo);
        await _db.SaveChangesAsync();
        _fotos.ExcluirArquivo(foto);
        return NoContent();
    }

    /// <summary>Últimas ações administrativas.</summary>
    [HttpGet("auditoria")]
    public async Task<IActionResult> Auditoria() =>
        Ok(await _db.Auditoria.AsNoTracking().OrderByDescending(r => r.Id).Take(100).ToListAsync());

    // ------------------------------------------------------------------ Auxiliares

    private async Task<IActionResult> Executar(int id, string acao, Action<Usuario> alterar, bool permitirSiMesmo = false)
    {
        var (admin, alvo, erro) = await CarregarAsync(id, permitirSiMesmo);
        if (erro != null) return erro;

        alterar(alvo!);
        Auditar(admin!, acao, alvo!);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>
    /// Carrega administrador e alvo. Um administrador não pode bloquear, rebaixar, resetar o 2FA ou excluir a si mesmo:
    /// isso evita deixar o sistema sem nenhum administrador por engano.
    /// </summary>
    private async Task<(Usuario? admin, Usuario? alvo, IActionResult? erro)> CarregarAsync(int id, bool permitirSiMesmo)
    {
        var adminId = User.ObterUsuarioId();
        if (id == adminId && !permitirSiMesmo)
            return (null, null, BadRequest(new { mensagem = "Você não pode executar esta ação na sua própria conta." }));

        var admin = await _db.Usuarios.FindAsync(adminId);
        var alvo = await _db.Usuarios.FindAsync(id);
        if (alvo == null) return (null, null, NotFound(new { mensagem = "Usuário não encontrado." }));
        return (admin, alvo, null);
    }

    private void Auditar(Usuario admin, string acao, Usuario alvo) => _db.Auditoria.Add(new RegistroAuditoria
    {
        AdminId = admin.Id,
        AdminEmail = admin.Email,
        Acao = acao,
        UsuarioAlvoId = alvo.Id,
        UsuarioAlvoEmail = alvo.Email,
        Ip = HttpContext.Connection.RemoteIpAddress?.ToString(),
    });
}
