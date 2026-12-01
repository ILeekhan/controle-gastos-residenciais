using Backend.Data;
using Backend.Dtos;
using Backend.Services;
using Backend.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Backend.Controllers;

/// <summary>Perfil do usuário logado.</summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class UsuariosController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAuthService _auth;
    private readonly IFotoPerfilService _fotos;
    private readonly TokenService _tokens;

    public UsuariosController(AppDbContext db, IAuthService auth, IFotoPerfilService fotos, TokenService tokens)
    {
        _tokens = tokens;
        _db = db;
        _auth = auth;
        _fotos = fotos;
    }

    [HttpGet("me")]
    public async Task<ActionResult<UsuarioResponse>> Obter()
    {
        var usuario = await _db.Usuarios.FindAsync(User.ObterUsuarioId());
        return usuario == null ? Unauthorized() : Ok(usuario.ParaResposta());
    }

    /// <summary>Atualiza nome e telefone. CPF, RG, e-mail e data de nascimento não podem ser alterados.</summary>
    [HttpPut("me")]
    public async Task<ActionResult<UsuarioResponse>> Atualizar([FromBody] AtualizarPerfilRequest req)
    {
        var usuario = await _db.Usuarios.FindAsync(User.ObterUsuarioId());
        if (usuario == null) return Unauthorized();

        var nome = (req.NomeCompleto ?? string.Empty).Trim();
        if (nome.Length < 3 || nome.Length > 120 || !nome.Contains(' '))
            throw new RegraNegocioException("Informe o nome completo (nome e sobrenome).");
        if (!Validadores.TelefoneValido(req.Telefone))
            throw new RegraNegocioException("Telefone inválido. Informe DDD + número, ex.: (11) 91234-5678.");

        usuario.NomeCompleto = nome;
        usuario.Telefone = Validadores.NormalizarTelefone(req.Telefone);
        await _db.SaveChangesAsync();
        return Ok(usuario.ParaResposta());
    }

    [HttpPut("me/senha")]
    [EnableRateLimiting(AuthController.PoliticaLimite)]
    public async Task<IActionResult> AlterarSenha([FromBody] AlterarSenhaRequest req)
    {
        var id = User.ObterUsuarioId();
        await _auth.AlterarSenhaAsync(id, req);
        // A troca de senha encerra as outras sessões; este dispositivo recebe uma sessão nova
        var usuario = await _db.Usuarios.FindAsync(id);
        var (token, expira) = _tokens.GerarTokenAcesso(usuario!);
        CookieSessao.Gravar(HttpContext, token, expira);
        return NoContent();
    }

    /// <summary>Envia/substitui a foto de perfil (JPG, PNG ou WEBP, até 2 MB). Campo do formulário: "foto".</summary>
    [HttpPost("me/foto")]
    [RequestSizeLimit(FotoPerfilService.TamanhoMaximo + 64 * 1024)]
    public async Task<ActionResult<UsuarioResponse>> EnviarFoto(IFormFile? foto)
    {
        var usuario = await _fotos.SalvarAsync(User.ObterUsuarioId(), foto);
        return Ok(usuario.ParaResposta());
    }

    /// <summary>Foto do usuário logado. Não fica em pasta pública: só quem está autenticado a recebe.</summary>
    [HttpGet("me/foto")]
    public async Task<IActionResult> ObterFoto()
    {
        var usuario = await _db.Usuarios.FindAsync(User.ObterUsuarioId());
        var caminho = _fotos.CaminhoArquivo(usuario?.FotoPerfil);
        if (caminho == null) return NotFound();

        Response.Headers.CacheControl = "private, max-age=3600";
        var tipo = Path.GetExtension(caminho) switch { ".png" => "image/png", ".webp" => "image/webp", _ => "image/jpeg" };
        return PhysicalFile(caminho, tipo);
    }

    [HttpDelete("me/foto")]
    public async Task<ActionResult<UsuarioResponse>> RemoverFoto()
    {
        var usuario = await _fotos.RemoverAsync(User.ObterUsuarioId());
        return Ok(usuario.ParaResposta());
    }

    /// <summary>Exclui a conta e todos os dados dela (pessoas, transações e foto).</summary>
    [HttpDelete("me")]
    public async Task<IActionResult> ExcluirConta()
    {
        var usuario = await _db.Usuarios.FindAsync(User.ObterUsuarioId());
        if (usuario == null) return Unauthorized();

        var foto = usuario.FotoPerfil;
        _db.Usuarios.Remove(usuario);
        await _db.SaveChangesAsync();
        _fotos.ExcluirArquivo(foto);
        CookieSessao.Remover(HttpContext);
        return NoContent();
    }
}
