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

    public AuthController(IAuthService auth)
    {
        _auth = auth;
    }

    /// <summary>Cria uma conta com e-mail e senha (somente maiores de 18 anos).</summary>
    [HttpPost("registrar")]
    [EnableRateLimiting(PoliticaLimite)]
    public async Task<ActionResult<AuthResponse>> Registrar([FromBody] RegistroRequest req) =>
        Ok(await _auth.RegistrarAsync(req));

    [HttpPost("login")]
    [EnableRateLimiting(PoliticaLimite)]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest req) =>
        Ok(await _auth.LoginAsync(req));

    /// <summary>Login/cadastro com Google ou Microsoft (Hotmail/Outlook) a partir do ID token do provedor.</summary>
    [HttpPost("social")]
    [EnableRateLimiting(PoliticaLimite)]
    public async Task<ActionResult<AuthResponse>> LoginSocial([FromBody] LoginSocialRequest req, CancellationToken ct) =>
        Ok(await _auth.LoginSocialAsync(req, ct));

    /// <summary>Conclui o cadastro de uma conta social nova informando CPF, RG, telefone e nascimento.</summary>
    [HttpPost("social/completar")]
    [EnableRateLimiting(PoliticaLimite)]
    public async Task<ActionResult<AuthResponse>> CompletarCadastroSocial([FromBody] CompletarCadastroSocialRequest req) =>
        Ok(await _auth.CompletarCadastroSocialAsync(req));

    /// <summary>Segunda etapa do login: código do aplicativo autenticador ou código de recuperação.</summary>
    [HttpPost("2fa/verificar")]
    [EnableRateLimiting(PoliticaLimite)]
    public async Task<ActionResult<AuthResponse>> VerificarDoisFatores([FromBody] VerificarDoisFatoresRequest req) =>
        Ok(await _auth.VerificarDoisFatoresAsync(req));

    /// <summary>Gera um novo segredo e o link otpauth:// (QR Code) para o aplicativo autenticador.</summary>
    [Authorize]
    [HttpPost("2fa/configurar")]
    public async Task<ActionResult<ConfigurarDoisFatoresResponse>> ConfigurarDoisFatores() =>
        Ok(await _auth.ConfigurarDoisFatoresAsync(User.ObterUsuarioId()));

    /// <summary>Confirma o primeiro código e ativa a verificação em duas etapas. Retorna os códigos de recuperação.</summary>
    [Authorize]
    [HttpPost("2fa/ativar")]
    [EnableRateLimiting(PoliticaLimite)]
    public async Task<ActionResult<CodigosRecuperacaoResponse>> AtivarDoisFatores([FromBody] CodigoRequest req) =>
        Ok(await _auth.AtivarDoisFatoresAsync(User.ObterUsuarioId(), req.Codigo));

    [Authorize]
    [HttpPost("2fa/desativar")]
    [EnableRateLimiting(PoliticaLimite)]
    public async Task<IActionResult> DesativarDoisFatores([FromBody] DesativarDoisFatoresRequest req)
    {
        await _auth.DesativarDoisFatoresAsync(User.ObterUsuarioId(), req.Codigo);
        return NoContent();
    }
}
