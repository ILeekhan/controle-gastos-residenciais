using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Backend.Services;

/// <summary>Identidade confirmada por um provedor externo.</summary>
/// <param name="EmailConfiavel">true quando o provedor garante que o e-mail pertence ao titular.</param>
public record IdentidadeSocial(string Provedor, string Id, string Email, string? Nome, bool EmailConfiavel);

public interface IValidadorTokenSocial
{
    Task<IdentidadeSocial> ValidarAsync(string provedor, string idToken, CancellationToken ct = default);
}

/// <summary>
/// Valida ID tokens (OpenID Connect) emitidos pelo Google e pela Microsoft (Hotmail/Outlook/Live).
/// Confere assinatura (chaves públicas do provedor), emissor, audiência (Client ID desta aplicação) e validade.
/// </summary>
public class ValidadorTokenSocial : IValidadorTokenSocial
{
    public const string Google = "google";
    public const string Microsoft = "microsoft";

    // Tenant fixo das contas pessoais Microsoft (Hotmail, Outlook.com, Live)
    private const string TenantContasPessoaisMicrosoft = "9188040d-6c67-4c5b-b112-36a304b66dad";

    private static readonly ConfigurationManager<OpenIdConnectConfiguration> ConfigGoogle = new(
        "https://accounts.google.com/.well-known/openid-configuration",
        new OpenIdConnectConfigurationRetriever(), new HttpDocumentRetriever());

    private readonly ConfigurationManager<OpenIdConnectConfiguration> _configMicrosoft;
    private readonly string? _googleClientId;
    private readonly string? _microsoftClientId;

    public ValidadorTokenSocial(IConfiguration config)
    {
        _googleClientId = config["Autenticacao:Google:ClientId"];
        _microsoftClientId = config["Autenticacao:Microsoft:ClientId"];
        var tenant = config["Autenticacao:Microsoft:Tenant"] ?? "consumers";
        _configMicrosoft = new(
            $"https://login.microsoftonline.com/{tenant}/v2.0/.well-known/openid-configuration",
            new OpenIdConnectConfigurationRetriever(), new HttpDocumentRetriever());
    }

    public async Task<IdentidadeSocial> ValidarAsync(string provedor, string idToken, CancellationToken ct = default)
    {
        provedor = provedor.Trim().ToLowerInvariant();
        var (clientId, gerenciador) = provedor switch
        {
            Google => (_googleClientId, ConfigGoogle),
            Microsoft => (_microsoftClientId, _configMicrosoft),
            _ => throw new RegraNegocioException("Provedor de login inválido."),
        };

        if (string.IsNullOrWhiteSpace(clientId))
            throw new RegraNegocioException(
                $"Login com {(provedor == Google ? "Google" : "Microsoft")} não está configurado no servidor.",
                StatusCodes.Status501NotImplemented);

        var oidc = await gerenciador.GetConfigurationAsync(ct);
        var parametros = new TokenValidationParameters
        {
            ValidateAudience = true,
            ValidAudience = clientId,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = oidc.SigningKeys,
            ValidateIssuer = true,
        };

        if (provedor == Google)
        {
            parametros.ValidIssuers = new[] { "accounts.google.com", "https://accounts.google.com" };
        }
        else
        {
            // O emissor da Microsoft contém o tenant do usuário; ele deve bater com a claim 'tid' do próprio token.
            parametros.IssuerValidator = (emissor, token, _) =>
            {
                var tid = (token as JwtSecurityToken)?.Claims.FirstOrDefault(c => c.Type == "tid")?.Value
                          ?? (token as Microsoft.IdentityModel.JsonWebTokens.JsonWebToken)?.Claims.FirstOrDefault(c => c.Type == "tid")?.Value;
                if (tid != null && emissor == $"https://login.microsoftonline.com/{tid}/v2.0") return emissor;
                throw new SecurityTokenInvalidIssuerException("Emissor Microsoft inválido.");
            };
        }

        JwtSecurityToken jwt;
        try
        {
            var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
            handler.ValidateToken(idToken, parametros, out var tokenValidado);
            jwt = (JwtSecurityToken)tokenValidado;
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            throw new RegraNegocioException("Não foi possível validar o login com o provedor. Tente novamente.",
                StatusCodes.Status401Unauthorized);
        }

        string? Claim(string tipo) => jwt.Claims.FirstOrDefault(c => c.Type == tipo)?.Value;

        var id = Claim("sub");
        if (provedor == Google)
        {
            var email = Claim("email");
            var verificado = string.Equals(Claim("email_verified"), "true", StringComparison.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(email) || !verificado)
                throw new RegraNegocioException("A conta Google precisa ter um e-mail verificado.", StatusCodes.Status401Unauthorized);
            return new IdentidadeSocial(Google, id, email.ToLowerInvariant(), Claim("name"), EmailConfiavel: true);
        }
        else
        {
            var email = Claim("email") ?? Claim("preferred_username");
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(email) || !email.Contains('@'))
                throw new RegraNegocioException("A conta Microsoft não informou um e-mail.", StatusCodes.Status401Unauthorized);
            // Contas pessoais (Hotmail/Outlook/Live) têm o e-mail verificado pela Microsoft;
            // em contas corporativas o e-mail pode ser editado pelo administrador do tenant.
            var confiavel = Claim("tid") == TenantContasPessoaisMicrosoft;
            return new IdentidadeSocial(Microsoft, id, email.ToLowerInvariant(), Claim("name"), confiavel);
        }
    }
}
