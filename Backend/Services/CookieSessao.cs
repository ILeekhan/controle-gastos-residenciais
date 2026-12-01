namespace Backend.Services;

/// <summary>
/// Cookie de sessão que transporta o JWT:
/// - HttpOnly: JavaScript não consegue ler (um XSS não rouba a sessão);
/// - SameSite=Strict: não é enviado em requisições iniciadas por outros sites (CSRF);
/// - Secure: só trafega por HTTPS (exceto em desenvolvimento local sobre HTTP).
/// </summary>
public static class CookieSessao
{
    public const string Nome = "cg_sessao";

    public static void Gravar(HttpContext ctx, string token, DateTime expira)
    {
        ctx.Response.Cookies.Append(Nome, token, Opcoes(ctx, expira));
    }

    public static void Remover(HttpContext ctx)
    {
        ctx.Response.Cookies.Delete(Nome, Opcoes(ctx, null));
    }

    private static CookieOptions Opcoes(HttpContext ctx, DateTime? expira)
    {
        var env = ctx.RequestServices.GetRequiredService<IWebHostEnvironment>();
        var config = ctx.RequestServices.GetRequiredService<IConfiguration>();
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = ctx.Request.IsHttps || !env.IsDevelopment(),
            SameSite = Enum.TryParse<SameSiteMode>(config["Seguranca:CookieSameSite"], out var modo) ? modo : SameSiteMode.Strict,
            Path = "/",
            Expires = expira,
            IsEssential = true,
        };
    }
}
