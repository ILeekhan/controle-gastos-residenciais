using Backend.Utils;

namespace Backend.Tests;

public class ValidadoresTests
{
    [Theory]
    [InlineData("529.982.247-25", true)]
    [InlineData("52998224725", true)]
    [InlineData("529.982.247-24", false)]
    [InlineData("111.111.111-11", false)]
    [InlineData("123", false)]
    public void Cpf(string cpf, bool esperado) => Assert.Equal(esperado, Validadores.CpfValido(cpf));

    [Theory]
    [InlineData("(11) 91234-5678", true)]
    [InlineData("(11) 3123-4567", true)]
    [InlineData("+55 11 91234-5678", true)]
    [InlineData("(11) 81234-5678", false)]
    [InlineData("(01) 91234-5678", false)]
    [InlineData("1234", false)]
    public void Telefone(string tel, bool esperado) => Assert.Equal(esperado, Validadores.TelefoneValido(tel));

    [Theory]
    [InlineData("12.345.678-X", true)]
    [InlineData("MG-12.345.678", true)] // prefixo do estado é ignorado
    [InlineData("1234", false)]
    [InlineData("X2345678", false)]
    public void Rg(string rg, bool esperado) => Assert.Equal(esperado, Validadores.RgValido(rg));

    [Fact]
    public void IdadeMinimaDe18Anos()
    {
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        Assert.Null(Validadores.ValidarNascimentoConta(hoje.AddYears(-18)));
        Assert.NotNull(Validadores.ValidarNascimentoConta(hoje.AddYears(-18).AddDays(1)));
        Assert.NotNull(Validadores.ValidarNascimentoConta(hoje.AddDays(1)));
        Assert.NotNull(Validadores.ValidarNascimentoConta(null));
    }

    [Fact]
    public void Idade29DeFevereiro() =>
        Assert.Equal(17, Validadores.CalcularIdade(new DateOnly(2008, 2, 29), new DateOnly(2026, 2, 28)));

    [Theory]
    [InlineData("Senha@123", true)]
    [InlineData("senha@123", false)]
    [InlineData("Senha1234", false)]
    [InlineData("S@1a", false)]
    public void Senha(string senha, bool valida) => Assert.Equal(valida, Validadores.ValidarSenha(senha) == null);
}

public class TotpTests
{
    // Vetor de teste da RFC 6238 (SHA-1, segredo "12345678901234567890"): T=59s -> 94287082 (8 dígitos)
    [Fact]
    public void VetorRfc6238()
    {
        var chave = System.Text.Encoding.ASCII.GetBytes("12345678901234567890");
        Assert.Equal("287082", Totp.GerarCodigo(chave, 59 / 30));
    }

    [Fact]
    public void Base32IdaEVolta()
    {
        var segredo = Totp.GerarSegredo();
        Assert.Equal(segredo, Totp.Base32Encode(Totp.Base32Decode(segredo)));
    }

    [Fact]
    public void RejeitaCodigoReutilizado()
    {
        var segredo = Totp.GerarSegredo();
        var agora = DateTimeOffset.UtcNow;
        var passo = Totp.PassoAtual(agora);
        var codigo = Totp.GerarCodigo(Totp.Base32Decode(segredo), passo);
        Assert.Equal(passo, Totp.Verificar(segredo, codigo, 0, agora));
        Assert.Null(Totp.Verificar(segredo, codigo, passo, agora));
    }
}
