using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Backend.Models;
using Microsoft.IdentityModel.Tokens;

namespace Backend.Services;

/// <summary>
/// Emite e valida os JWTs da aplicação. Cada finalidade usa uma audiência diferente, de forma que
/// um token temporário (2FA ou cadastro social) nunca é aceito como token de acesso.
/// </summary>
public class TokenService
{
    public const string Emissor = "controle-gastos-residenciais";
    public const string AudienciaAcesso = "controle-gastos-api";
    public const string AudienciaDoisFatores = "controle-gastos-2fa";
    public const string AudienciaCadastroSocial = "controle-gastos-cadastro-social";

    public const string ClaimProvedor = "provedor";
    public const string ClaimVersaoSessao = "ver";
    public const string ClaimProvedorId = "provedor_id";

    private readonly SymmetricSecurityKey _chave;
    private readonly TimeSpan _duracaoAcesso;

    public TokenService(IConfiguration config)
    {
        _chave = ObterChave(config);
        _duracaoAcesso = TimeSpan.FromMinutes(config.GetValue("Jwt:DuracaoMinutos", 120));
    }

    public static SymmetricSecurityKey ObterChave(IConfiguration config)
    {
        var segredo = config["Jwt:Chave"];
        if (string.IsNullOrWhiteSpace(segredo) || Encoding.UTF8.GetByteCount(segredo) < 32)
            throw new InvalidOperationException(
                "Configure 'Jwt:Chave' com pelo menos 32 caracteres (appsettings, variável de ambiente Jwt__Chave ou user-secrets).");
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(segredo));
    }

    public static TokenValidationParameters ParametrosValidacao(SymmetricSecurityKey chave, string audiencia) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = Emissor,
        ValidateAudience = true,
        ValidAudience = audiencia,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = chave,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = ClaimTypes.Name,
    };

    public (string Token, DateTime ExpiraEm) GerarTokenAcesso(Usuario usuario)
    {
        var expira = DateTime.UtcNow.Add(_duracaoAcesso);
        var token = Gerar(AudienciaAcesso, expira, new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new Claim(ClaimVersaoSessao, usuario.VersaoSessao.ToString()),
        });
        return (token, expira);
    }

    public string GerarTokenDoisFatores(Usuario usuario) =>
        Gerar(AudienciaDoisFatores, DateTime.UtcNow.AddMinutes(5), new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new Claim(ClaimVersaoSessao, usuario.VersaoSessao.ToString()),
        });

    public string GerarTokenCadastroSocial(IdentidadeSocial identidade) =>
        Gerar(AudienciaCadastroSocial, DateTime.UtcNow.AddMinutes(15), new[]
        {
            new Claim(ClaimProvedor, identidade.Provedor),
            new Claim(ClaimProvedorId, identidade.Id),
            new Claim(JwtRegisteredClaimNames.Email, identidade.Email),
            new Claim(JwtRegisteredClaimNames.Name, identidade.Nome ?? string.Empty),
        });

    /// <summary>Valida um token temporário e devolve suas claims, ou null se inválido/expirado.</summary>
    public ClaimsPrincipal? Validar(string? token, string audiencia)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        try
        {
            return handler.ValidateToken(token, ParametrosValidacao(_chave, audiencia), out _);
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            return null;
        }
    }

    private string Gerar(string audiencia, DateTime expira, IEnumerable<Claim> claims)
    {
        var descritor = new SecurityTokenDescriptor
        {
            Issuer = Emissor,
            Audience = audiencia,
            Subject = new ClaimsIdentity(claims.Append(new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()))),
            Expires = expira,
            SigningCredentials = new SigningCredentials(_chave, SecurityAlgorithms.HmacSha256),
        };
        var handler = new JwtSecurityTokenHandler();
        return handler.WriteToken(handler.CreateToken(descritor));
    }
}
