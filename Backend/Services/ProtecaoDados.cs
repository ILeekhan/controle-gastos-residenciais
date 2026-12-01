using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;

namespace Backend.Services;

/// <summary>
/// Proteção de dados pessoais em repouso (LGPD):
/// - Cifra campos sensíveis (CPF, RG, telefone, segredos 2FA) com a Data Protection API (AES-256-CBC + HMAC),
///   de forma que uma cópia vazada do banco não exponha esses dados sem as chaves.
/// - Gera um HMAC-SHA256 determinístico do CPF para garantir unicidade e permitir busca sem guardar o CPF em claro.
/// </summary>
public class ProtecaoDados
{
    private const string Prefixo = "enc:";
    private readonly IDataProtector _protetor;
    private readonly byte[] _chavePesquisa;

    public ProtecaoDados(IDataProtectionProvider provedor, IConfiguration config)
    {
        _protetor = provedor.CreateProtector("ControleGastos.DadosPessoais.v1");
        var chave = config["Seguranca:ChavePesquisa"];
        if (string.IsNullOrWhiteSpace(chave) || Encoding.UTF8.GetByteCount(chave) < 32)
            throw new InvalidOperationException(
                "Configure 'Seguranca:ChavePesquisa' com pelo menos 32 caracteres (variável de ambiente Seguranca__ChavePesquisa).");
        _chavePesquisa = Encoding.UTF8.GetBytes(chave);
    }

    public string Cifrar(string valor) => Prefixo + _protetor.Protect(valor);

    /// <summary>Decifra; valores antigos gravados sem criptografia (sem prefixo) são devolvidos como estão.</summary>
    public string Decifrar(string valor) =>
        valor.StartsWith(Prefixo, StringComparison.Ordinal) ? _protetor.Unprotect(valor[Prefixo.Length..]) : valor;

    public string HashPesquisa(string valor) =>
        Convert.ToHexString(HMACSHA256.HashData(_chavePesquisa, Encoding.UTF8.GetBytes(valor)));

    /// <summary>Máscara para exibição: ***.982.247-** (padrão usado em documentos públicos).</summary>
    public static string MascararCpf(string cpf) =>
        cpf.Length == 11 ? $"***.{cpf[3..6]}.{cpf[6..9]}-**" : "***";

    /// <summary>Exibe somente os 3 últimos caracteres do RG.</summary>
    public static string MascararRg(string rg) =>
        rg.Length > 3 ? new string('*', rg.Length - 3) + rg[^3..] : "***";
}
