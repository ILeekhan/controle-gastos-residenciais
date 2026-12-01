using System.Buffers.Binary;
using System.Text;

namespace Backend.Utils;

/// <summary>
/// Remove metadados de imagens antes de gravá-las. Fotos de celular costumam trazer EXIF com
/// localização GPS, modelo do aparelho e data/hora — informações pessoais que não devem vazar.
/// Os dados de pixel não são alterados.
/// </summary>
public static class MetadadosImagem
{
    public static byte[] Remover(byte[] dados, string extensao) => extensao switch
    {
        ".jpg" => LimparJpeg(dados),
        ".png" => LimparPng(dados),
        ".webp" => LimparWebp(dados),
        _ => dados,
    };

    /// <summary>JPEG: descarta segmentos APP1 (EXIF/XMP), APP3–APP15 e comentários. Mantém APP0 (JFIF) e APP2 (perfil de cor).</summary>
    private static byte[] LimparJpeg(byte[] b)
    {
        using var saida = new MemoryStream(b.Length);
        saida.Write(b, 0, 2); // SOI
        var pos = 2;
        while (pos + 4 <= b.Length)
        {
            if (b[pos] != 0xFF) throw Invalida();
            var marcador = b[pos + 1];
            if (marcador == 0xFF) { pos++; continue; } // byte de preenchimento
            if (marcador == 0xDA) // início dos dados da imagem: copia o restante
            {
                saida.Write(b, pos, b.Length - pos);
                return saida.ToArray();
            }
            if (marcador is >= 0xD0 and <= 0xD7 or 0x01)
            {
                saida.Write(b, pos, 2);
                pos += 2;
                continue;
            }
            var tamanho = (b[pos + 2] << 8) | b[pos + 3];
            var fim = pos + 2 + tamanho;
            if (tamanho < 2 || fim > b.Length) throw Invalida();
            var descartar = marcador == 0xE1 || (marcador >= 0xE3 && marcador <= 0xEF) || marcador == 0xFE;
            if (!descartar) saida.Write(b, pos, fim - pos);
            pos = fim;
        }
        throw Invalida();
    }

    /// <summary>PNG: descarta blocos de texto (tEXt/zTXt/iTXt), EXIF (eXIf) e data (tIME).</summary>
    private static byte[] LimparPng(byte[] b)
    {
        string[] descartar = { "tEXt", "zTXt", "iTXt", "eXIf", "tIME" };
        using var saida = new MemoryStream(b.Length);
        saida.Write(b, 0, 8);
        var pos = 8;
        while (pos + 12 <= b.Length)
        {
            var tamanho = (int)BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(pos));
            var tipo = Encoding.ASCII.GetString(b, pos + 4, 4);
            var fim = pos + 12 + tamanho;
            if (tamanho < 0 || fim > b.Length) throw Invalida();
            if (!descartar.Contains(tipo)) saida.Write(b, pos, fim - pos);
            pos = fim;
            if (tipo == "IEND") return saida.ToArray();
        }
        throw Invalida();
    }

    /// <summary>WEBP: descarta os blocos EXIF e XMP e desliga os indicadores correspondentes no cabeçalho VP8X.</summary>
    private static byte[] LimparWebp(byte[] b)
    {
        using var saida = new MemoryStream(b.Length);
        saida.Write(b, 0, 12); // "RIFF" + tamanho + "WEBP" (tamanho corrigido no final)
        var pos = 12;
        while (pos + 8 <= b.Length)
        {
            var tipo = Encoding.ASCII.GetString(b, pos, 4);
            var tamanho = (int)BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(pos + 4));
            var fim = pos + 8 + tamanho + (tamanho % 2);
            if (tamanho < 0 || pos + 8 + tamanho > b.Length) throw Invalida();
            fim = Math.Min(fim, b.Length);
            if (tipo is not ("EXIF" or "XMP "))
            {
                var bloco = b[pos..fim];
                if (tipo == "VP8X" && bloco.Length > 8) bloco[8] &= unchecked((byte)~0x0C); // bits EXIF (0x08) e XMP (0x04)
                saida.Write(bloco);
            }
            pos = fim;
        }
        var resultado = saida.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(resultado.AsSpan(4), (uint)(resultado.Length - 8));
        return resultado;
    }

    private static Backend.Services.RegraNegocioException Invalida() =>
        new("Imagem inválida ou corrompida.");
}
