using System.Threading.RateLimiting;
using Backend.Controllers;
using Backend.Data;
using Backend.Models;
using Backend.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Permite guardar segredos locais (chave JWT, Client IDs) fora do controle de versão
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

// Em produção, recusa iniciar com as chaves de exemplo do appsettings.Development.json
if (!builder.Environment.IsDevelopment())
{
    foreach (var chave in new[] { "Jwt:Chave", "Seguranca:ChavePesquisa" })
    {
        var valor = builder.Configuration[chave] ?? string.Empty;
        if (valor.Contains("desenvolvimento", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"'{chave}' está com o valor de desenvolvimento. Defina uma chave própria em produção.");
    }
}

// Limite global de tamanho do corpo das requisições (a foto de perfil tem limite próprio de 2 MB)
builder.WebHost.ConfigureKestrel(o =>
{
    o.Limits.MaxRequestBodySize = 3 * 1024 * 1024;
    o.AddServerHeader = false; // não anuncia o servidor (Kestrel) nas respostas
});

builder.Services.AddControllers(o => o.Filters.Add<RegraNegocioFilter>())
    .ConfigureApiBehaviorOptions(o =>
    {
        // Erros de validação no mesmo formato das demais mensagens da API: { mensagem, erros }
        o.InvalidModelStateResponseFactory = ctx =>
        {
            var erros = ctx.ModelState.Values.SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrEmpty(e.ErrorMessage) ? "Dados inválidos." : e.ErrorMessage)
                .Distinct().ToList();
            return new BadRequestObjectResult(new { Mensagem = erros.FirstOrDefault() ?? "Dados inválidos.", Erros = erros });
        };
    });

// Chaves de criptografia dos dados pessoais (CPF, RG, telefone, segredos 2FA).
// IMPORTANTE: faça backup da pasta de chaves — sem ela os dados cifrados não podem ser lidos.
var pastaChaves = builder.Configuration["Seguranca:PastaChaves"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "ChavesProtecao");
builder.Services.AddDataProtection()
    .SetApplicationName("ControleGastosResidenciais")
    .PersistKeysToFileSystem(new DirectoryInfo(pastaChaves));
builder.Services.AddSingleton<ProtecaoDados>();

// Banco SQLite
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Serviços
builder.Services.AddScoped<IPessoaService, PessoaService>();
builder.Services.AddScoped<ITransacaoService, TransacaoService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IFotoPerfilService, FotoPerfilService>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<IValidadorTokenSocial, ValidadorTokenSocial>();
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddSingleton(TimeProvider.System);

// Autenticação JWT. O token chega pelo cookie httpOnly (navegador) ou pelo cabeçalho Authorization (Swagger/testes).
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = TokenService.ParametrosValidacao(
            TokenService.ObterChave(builder.Configuration), TokenService.AudienciaAcesso);
        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                if (string.IsNullOrEmpty(ctx.Token) && !ctx.Request.Headers.ContainsKey("Authorization"))
                    ctx.Token = ctx.Request.Cookies[CookieSessao.Nome];
                return Task.CompletedTask;
            },
            // Revogação: o token só vale se o usuário ainda existe e a versão de sessão não mudou
            OnTokenValidated = async ctx =>
            {
                var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var sub = ctx.Principal?.FindFirst("sub")?.Value;
                var versao = ctx.Principal?.FindFirst(TokenService.ClaimVersaoSessao)?.Value;
                var atual = int.TryParse(sub, out var id)
                    ? await db.Usuarios.Where(u => u.Id == id)
                        .Select(u => new { u.VersaoSessao, u.Perfil, u.Bloqueado, u.DoisFatoresAtivo })
                        .FirstOrDefaultAsync()
                    : null;
                if (atual == null || atual.Bloqueado || atual.VersaoSessao.ToString() != versao)
                {
                    ctx.Fail("Sessão encerrada.");
                    return;
                }
                // Perfil e 2FA vêm do banco (não do token): rebaixar um administrador tem efeito imediato
                ((System.Security.Claims.ClaimsIdentity)ctx.Principal!.Identity!).AddClaims(new[]
                {
                    new System.Security.Claims.Claim(Perfis.ClaimPerfil, atual.Perfil),
                    new System.Security.Claims.Claim(Perfis.ClaimDoisFatores, atual.DoisFatoresAtivo ? "true" : "false"),
                });
            },
        };
    });
builder.Services.AddAuthorization(o =>
    o.AddPolicy(Perfis.PoliticaAdmin, p => p
        .RequireClaim(Perfis.ClaimPerfil, Perfis.Administrador)
        .RequireClaim(Perfis.ClaimDoisFatores, "true")));

// Limites de requisições: rígido nos endpoints de autenticação e um teto geral contra abuso
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(AuthController.PoliticaLimite, ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 300, Window = TimeSpan.FromMinutes(1) }));
    o.OnRejected = async (ctx, ct) =>
        await ctx.HttpContext.Response.WriteAsJsonAsync(
            new { mensagem = "Muitas tentativas. Aguarde um minuto e tente novamente." }, ct);
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Controle de Gastos Residenciais", Version = "v1" });
    var esquema = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" },
    };
    c.AddSecurityDefinition("Bearer", esquema);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement { { esquema, Array.Empty<string>() } });
});

// CORS: apenas as origens do frontend configuradas (padrão: http://localhost:3000), com cookies
var origens = builder.Configuration.GetSection("Cors:Origens").Get<string[]>() ?? new[] { "http://localhost:3000" };
builder.Services.AddCors(p => p.AddPolicy("Frontend", b =>
    b.WithOrigins(origens).AllowAnyMethod().WithHeaders("Content-Type", "X-Requested-With").AllowCredentials()));

var app = builder.Build();

// Aplica as migrations pendentes automaticamente ao iniciar
using (var escopo = app.Services.CreateScope())
{
    escopo.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

// Criação do primeiro administrador, somente por quem tem acesso ao servidor:
//   dotnet run -- --promover-admin email@exemplo.com
var emailAdmin = app.Configuration["promover-admin"];
if (!string.IsNullOrWhiteSpace(emailAdmin))
{
    using var escopo = app.Services.CreateScope();
    var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
    var email = emailAdmin.Trim().ToLowerInvariant();
    var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Email == email);
    if (usuario == null)
    {
        Console.Error.WriteLine($"Nenhuma conta com o e-mail {email}. Cadastre a conta pelo site e rode o comando novamente.");
        Environment.ExitCode = 1;
        return;
    }
    usuario.Perfil = Perfis.Administrador;
    usuario.Bloqueado = false;
    db.Auditoria.Add(new RegistroAuditoria
    {
        AdminEmail = "linha de comando (servidor)",
        Acao = "promover",
        UsuarioAlvoId = usuario.Id,
        UsuarioAlvoEmail = usuario.Email,
    });
    await db.SaveChangesAsync();
    Console.WriteLine($"{usuario.Email} agora é ADMINISTRADOR.");
    if (!usuario.DoisFatoresAtivo)
        Console.WriteLine("Atenção: ative a verificação em duas etapas no perfil — o painel de administração exige 2FA.");
    return;
}

// Erros não tratados viram { mensagem } com status adequado (regras de negócio são tratadas pelo RegraNegocioFilter).
// Detalhes técnicos (stack trace, SQL) nunca são enviados ao cliente.
app.UseExceptionHandler(erro => erro.Run(async ctx =>
{
    var ex = ctx.Features.Get<IExceptionHandlerFeature>()?.Error;
    var (status, mensagem) = ex switch
    {
        RegraNegocioException r => (r.StatusCode, r.Message),
        UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Usuário não autenticado."),
        BadHttpRequestException b when b.StatusCode == StatusCodes.Status413PayloadTooLarge =>
            (StatusCodes.Status413PayloadTooLarge, "Arquivo muito grande."),
        _ => (StatusCodes.Status500InternalServerError, "Erro interno no servidor. Tente novamente."),
    };
    ctx.Response.StatusCode = status;
    await ctx.Response.WriteAsJsonAsync(new { mensagem });
}));

// Cabeçalhos de segurança em todas as respostas
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h.XContentTypeOptions = "nosniff";                 // impede o navegador de "adivinhar" o tipo do conteúdo
    h.XFrameOptions = "DENY";                          // impede embutir a API em iframes (clickjacking)
    h["Referrer-Policy"] = "no-referrer";
    h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
    h["Cross-Origin-Resource-Policy"] = "same-site";   // outros sites não conseguem carregar fotos/respostas
    if (!ctx.Request.Path.StartsWithSegments("/swagger"))
        h.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
    if (ctx.Request.Path.StartsWithSegments("/api") && !ctx.Request.Path.Value!.EndsWith("/foto"))
        h.CacheControl = "no-store";                   // dados pessoais não ficam em cache de navegador/proxy
    await next();
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseCors("Frontend");

// Proteção CSRF: toda requisição que altera dados precisa do cabeçalho X-Requested-With (que um formulário
// ou link de outro site não consegue enviar sem passar pelo CORS) ou de um token explícito no Authorization.
app.Use(async (ctx, next) =>
{
    var metodo = ctx.Request.Method;
    var alteraDados = !(HttpMethods.IsGet(metodo) || HttpMethods.IsHead(metodo) || HttpMethods.IsOptions(metodo));
    if (alteraDados && ctx.Request.Path.StartsWithSegments("/api")
        && !ctx.Request.Headers.ContainsKey("Authorization")
        && ctx.Request.Headers["X-Requested-With"] != "XMLHttpRequest")
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        await ctx.Response.WriteAsJsonAsync(new { mensagem = "Requisição bloqueada por segurança." });
        return;
    }
    await next();
});

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Exposto para testes de integração
public partial class Program { }
