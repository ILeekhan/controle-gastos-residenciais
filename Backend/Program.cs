using System.Threading.RateLimiting;
using Backend.Controllers;
using Backend.Data;
using Backend.Models;
using Backend.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Permite guardar segredos locais (chave JWT, Client IDs) fora do controle de versão
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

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

// Autenticação JWT (apenas tokens de acesso; tokens temporários usam outra audiência)
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = TokenService.ParametrosValidacao(
            TokenService.ObterChave(builder.Configuration), TokenService.AudienciaAcesso);
    });
builder.Services.AddAuthorization();

// Limite de tentativas nos endpoints de autenticação (por IP)
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(AuthController.PoliticaLimite, ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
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

// CORS: apenas as origens do frontend configuradas (padrão: http://localhost:3000)
var origens = builder.Configuration.GetSection("Cors:Origens").Get<string[]>() ?? new[] { "http://localhost:3000" };
builder.Services.AddCors(p => p.AddPolicy("Frontend", b =>
    b.WithOrigins(origens).AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

// Aplica as migrations pendentes automaticamente ao iniciar
using (var escopo = app.Services.CreateScope())
{
    escopo.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

// Erros não tratados viram { mensagem } com status adequado (regras de negócio são tratadas pelo RegraNegocioFilter)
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

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHttpsRedirection();
}

// Fotos de perfil (nomes aleatórios, não adivinháveis)
var pastaFotos = FotoPerfilService.CaminhoPasta(app.Environment);
Directory.CreateDirectory(pastaFotos);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(pastaFotos),
    RequestPath = "/" + FotoPerfilService.PastaPublica,
    OnPrepareResponse = c => c.Context.Response.Headers["X-Content-Type-Options"] = "nosniff",
});

app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Exposto para testes de integração
public partial class Program { }
