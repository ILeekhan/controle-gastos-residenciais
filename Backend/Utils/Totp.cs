using System.Security.Cryptography;
using System.Text;

namespace Backend.Utils;

/// <summary>
/// Implementação de TOTP (RFC 6238) compatível com Google Authenticator,
/// Microsoft Authenticator, Authy etc.: SHA-1, 6 dígitos, intervalo de 30 segundos.
/// </summary>
public static class Totp
{
    private const int Digitos = 6;
    private const int IntervaloSegundos = 30;
    private const string AlfabetoBase32 = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string GerarSegredo() => Base32Encode(RandomNumberGenerator.GetBytes(20));

    public static string MontarUriOtpAuth(string emissor, string conta, string segredo) =>
        $"otpauth://totp/{Uri.EscapeDataString(emissor)}:{Uri.EscapeDataString(conta)}" +
        $"?secret={segredo}&issuer={Uri.EscapeDataString(emissor)}&algorithm=SHA1&digits={Digitos}&period={IntervaloSegundos}";

    public static long PassoAtual(DateTimeOffset agora) => agora.ToUnixTimeSeconds() / IntervaloSegundos;

    /// <summary>
    /// Verifica o código aceitando ±1 intervalo (tolerância a relógio). Retorna o passo
    /// correspondente, ou null se inválido ou se não for mais novo que <paramref name="ultimoPassoUsado"/>.
    /// </summary>
    public static long? Verificar(string segredo, string? codigo, long ultimoPassoUsado, DateTimeOffset agora)
    {
        codigo = Validadores.SomenteDigitos(codigo);
        if (codigo.Length != Digitos) return null;

        var chave = Base32Decode(segredo);
        var atual = PassoAtual(agora);
        for (var delta = -1; delta <= 1; delta++)
        {
            var passo = atual + delta;
            if (passo <= ultimoPassoUsado) continue; // código já utilizado
            var esperado = Encoding.ASCII.GetBytes(GerarCodigo(chave, passo));
            if (CryptographicOperations.FixedTimeEquals(esperado, Encoding.ASCII.GetBytes(codigo)))
                return passo;
        }
        return null;
    }

    public static string GerarCodigo(byte[] chave, long passo)
    {
        var contador = BitConverter.GetBytes(passo);
        if (BitConverter.IsLittleEndian) Array.Reverse(contador);

        using var hmac = new HMACSHA1(chave);
        var hash = hmac.ComputeHash(contador);
        var offset = hash[^1] & 0x0F;
        var binario = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (binario % 1_000_000).ToString("D6");
    }

    public static string Base32Encode(byte[] dados)
    {
        var sb = new StringBuilder();
        int buffer = 0, bits = 0;
        foreach (var b in dados)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                sb.Append(AlfabetoBase32[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }
        }
        if (bits > 0) sb.Append(AlfabetoBase32[(buffer << (5 - bits)) & 31]);
        return sb.ToString();
    }

    public static byte[] Base32Decode(string texto)
    {
        texto = texto.TrimEnd('=').ToUpperInvariant();
        var saida = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (var c in texto)
        {
            var valor = AlfabetoBase32.IndexOf(c);
            if (valor < 0) throw new FormatException("Segredo Base32 inválido.");
            buffer = (buffer << 5) | valor;
            bits += 5;
            if (bits >= 8)
            {
                saida.Add((byte)((buffer >> (bits - 8)) & 0xFF));
                bits -= 8;
            }
        }
        return saida.ToArray();
    }
}
