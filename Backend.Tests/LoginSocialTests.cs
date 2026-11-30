using System.Net;
using System.Net.Http.Json;
using Backend.Data;
using Backend.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Backend.Tests;

/// <summary>Simula o Google/Microsoft: o "idToken" é "provedor|id|email|confiavel".</summary>
public class ValidadorFalso : IValidadorTokenSocial
{
    public Task<IdentidadeSocial> ValidarAsync(string provedor, string idToken, CancellationToken ct = default)
    {
        var p = idToken.Split('|');
        return Task.FromResult(new IdentidadeSocial(provedor, p[0], p[1], "Fulano de Tal", p[2] == "1"));
    }
}

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _conexao = new("Data Source=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _conexao.Open();
        builder.UseEnvironment("Development");
        builder.ConfigureServices(s =>
        {
            s.RemoveAll<DbContextOptions<AppDbContext>>();
            s.AddDbContext<AppDbContext>(o => o.UseSqlite(_conexao));
            s.RemoveAll<IValidadorTokenSocial>();
            s.AddSingleton<IValidadorTokenSocial, ValidadorFalso>();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _conexao.Dispose();
    }
}

public class LoginSocialTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _http;

    public LoginSocialTests(ApiFactory f) => _http = f.CreateClient();

    private record Resposta(string? Token, bool RequerCadastro, string? TokenCadastro, bool RequerDoisFatores, string? Mensagem);

    [Fact]
    public async Task PrimeiroAcessoExigeCompletarCadastroEMaioridade()
    {
        var r = await (await _http.PostAsJsonAsync("/api/Auth/social", new { provedor = "google", idToken = "g1|ana@gmail.com|1" }))
            .Content.ReadFromJsonAsync<Resposta>();
        Assert.True(r!.RequerCadastro);
        Assert.Null(r.Token);

        var dados = new { tokenCadastro = r.TokenCadastro, nomeCompleto = "Ana Souza", cpf = "52998224725", rg = "123456789",
            telefone = "11912345678", dataNascimento = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-17).ToString("yyyy-MM-dd") };
        var menor = await _http.PostAsJsonAsync("/api/Auth/social/completar", dados);
        Assert.Equal(HttpStatusCode.BadRequest, menor.StatusCode);

        var ok = await _http.PostAsJsonAsync("/api/Auth/social/completar", dados with { dataNascimento = "1990-01-01" });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.NotNull((await ok.Content.ReadFromJsonAsync<Resposta>())!.Token);

        // Segundo acesso: entra direto
        var denovo = await (await _http.PostAsJsonAsync("/api/Auth/social", new { provedor = "google", idToken = "g1|ana@gmail.com|1" }))
            .Content.ReadFromJsonAsync<Resposta>();
        Assert.NotNull(denovo!.Token);

        // Token de cadastro não serve como token de acesso
        var req = new HttpRequestMessage(HttpMethod.Get, "/api/Pessoas");
        req.Headers.Authorization = new("Bearer", r.TokenCadastro);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _http.SendAsync(req)).StatusCode);
    }

    [Fact]
    public async Task VinculaContaExistenteSomenteComEmailConfiavel()
    {
        var registro = await _http.PostAsJsonAsync("/api/Auth/registrar", new
        {
            nomeCompleto = "Bruno Lima", email = "bruno@hotmail.com", senha = "Senha@123", confirmacaoSenha = "Senha@123",
            cpf = "39053344705", rg = "987654321", telefone = "21987654321", dataNascimento = "1980-03-03",
        });
        Assert.Equal(HttpStatusCode.OK, registro.StatusCode);

        var naoConfiavel = await _http.PostAsJsonAsync("/api/Auth/social", new { provedor = "microsoft", idToken = "m-corp|bruno@hotmail.com|0" });
        Assert.Equal(HttpStatusCode.Conflict, naoConfiavel.StatusCode);

        var confiavel = await (await _http.PostAsJsonAsync("/api/Auth/social", new { provedor = "microsoft", idToken = "m1|bruno@hotmail.com|1" }))
            .Content.ReadFromJsonAsync<Resposta>();
        Assert.NotNull(confiavel!.Token);
    }
}
