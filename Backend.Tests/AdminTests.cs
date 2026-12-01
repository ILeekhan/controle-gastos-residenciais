using System.Net;
using System.Net.Http.Json;
using Backend.Data;
using Backend.Models;
using Backend.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Tests;

public class AdminTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _f;
    public AdminTests(ApiFactory f) => _f = f;

    private HttpClient NovoCliente()
    {
        var c = _f.CreateClient();
        c.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        return c;
    }

    private static string GerarCpf(int semente)
    {
        var r = new Random(semente);
        var d = Enumerable.Range(0, 9).Select(_ => r.Next(10)).ToList();
        foreach (var t in new[] { 9, 10 })
        {
            var soma = Enumerable.Range(0, t).Sum(i => d[i] * (t + 1 - i));
            var resto = soma % 11;
            d.Add(resto < 2 ? 0 : 11 - resto);
        }
        return string.Concat(d);
    }

    private async Task<(HttpClient cliente, int id)> CriarContaAsync(string email, int semente)
    {
        var c = NovoCliente();
        var r = await c.PostAsJsonAsync("/api/Auth/registrar", new
        {
            nomeCompleto = "Pessoa Teste", email, senha = "Senha@123", confirmacaoSenha = "Senha@123",
            cpf = GerarCpf(semente), rg = "123456789", telefone = "11912345678", dataNascimento = "1990-01-01",
        });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        using var escopo = _f.Services.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        return (c, (await db.Usuarios.FirstAsync(u => u.Email == email)).Id);
    }

    private void TornarAdmin(int id)
    {
        using var escopo = _f.Services.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Usuarios.Find(id)!.Perfil = Perfis.Administrador;
        db.SaveChanges();
    }

    private static async Task AtivarDoisFatoresAsync(HttpClient c)
    {
        var cfg = await (await c.PostAsync("/api/Auth/2fa/configurar", null)).Content.ReadFromJsonAsync<Dictionary<string, string>>();
        var codigo = Totp.GerarCodigo(Totp.Base32Decode(cfg!["segredo"]), Totp.PassoAtual(DateTimeOffset.UtcNow));
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/api/Auth/2fa/ativar", new { codigo })).StatusCode);
    }

    [Fact]
    public async Task UsuarioComumNaoAcessaPainel()
    {
        var (c, _) = await CriarContaAsync("comum@teste.com", 1);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/Admin/resumo")).StatusCode);
    }

    [Fact]
    public async Task AdministradorPrecisaDe2FA()
    {
        var (c, id) = await CriarContaAsync("admin-sem2fa@teste.com", 2);
        TornarAdmin(id);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/Admin/resumo")).StatusCode);

        await AtivarDoisFatoresAsync(c);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/Admin/resumo")).StatusCode);
    }

    [Fact]
    public async Task BloqueioEncerraSessaoEImpedeLogin()
    {
        var (admin, adminId) = await CriarContaAsync("admin-bloq@teste.com", 3);
        TornarAdmin(adminId);
        await AtivarDoisFatoresAsync(admin);
        var (alvo, alvoId) = await CriarContaAsync("alvo@teste.com", 4);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"/api/Admin/usuarios/{alvoId}/bloquear", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await alvo.GetAsync("/api/Usuarios/me")).StatusCode);

        var login = await NovoCliente().PostAsJsonAsync("/api/Auth/login", new { email = "alvo@teste.com", senha = "Senha@123" });
        Assert.Equal(HttpStatusCode.Forbidden, login.StatusCode);

        // Senha errada em conta bloqueada continua dando a mensagem genérica (não revela o bloqueio a terceiros)
        var errada = await NovoCliente().PostAsJsonAsync("/api/Auth/login", new { email = "alvo@teste.com", senha = "Errada@123" });
        Assert.Equal(HttpStatusCode.Unauthorized, errada.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"/api/Admin/usuarios/{alvoId}/desbloquear", null)).StatusCode);
        var denovo = await NovoCliente().PostAsJsonAsync("/api/Auth/login", new { email = "alvo@teste.com", senha = "Senha@123" });
        Assert.Equal(HttpStatusCode.OK, denovo.StatusCode);

        var auditoria = await admin.GetFromJsonAsync<List<Dictionary<string, object>>>("/api/Admin/auditoria");
        Assert.Contains(auditoria!, r => r["acao"].ToString() == "bloquear" && r["usuarioAlvoEmail"].ToString() == "alvo@teste.com");
    }

    [Fact]
    public async Task AdministradorNaoAgeSobreSiMesmo()
    {
        var (admin, adminId) = await CriarContaAsync("admin-self@teste.com", 5);
        TornarAdmin(adminId);
        await AtivarDoisFatoresAsync(admin);

        foreach (var acao in new[] { "bloquear", "rebaixar", "resetar-2fa" })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/Admin/usuarios/{adminId}/{acao}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.DeleteAsync($"/api/Admin/usuarios/{adminId}")).StatusCode);
    }

    [Fact]
    public async Task RebaixarTiraAcessoNaHoraEListagemMascaraCpf()
    {
        var (a1, id1) = await CriarContaAsync("admin1@teste.com", 6);
        var (a2, id2) = await CriarContaAsync("admin2@teste.com", 7);
        TornarAdmin(id1); TornarAdmin(id2);
        await AtivarDoisFatoresAsync(a1);
        await AtivarDoisFatoresAsync(a2);

        var lista = await (await a1.GetAsync("/api/Admin/usuarios?busca=admin2")).Content.ReadAsStringAsync();
        Assert.Contains("***.", lista);
        Assert.DoesNotContain(GerarCpf(7), lista);

        Assert.Equal(HttpStatusCode.NoContent, (await a1.PostAsync($"/api/Admin/usuarios/{id2}/rebaixar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await a2.GetAsync("/api/Admin/resumo")).StatusCode);
    }
}
