using System.Text;
using Backend.Services;
using Backend.Utils;

namespace Backend.Tests;

public class SegurancaTests
{
    [Fact]
    public void RemoveExifDoJpeg()
    {
        var exif = Encoding.ASCII.GetBytes("Exif\0\0GPS:-23.55,-46.63;Modelo:Celular");
        var jpeg = new List<byte> { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x04, 0x4A, 0x46 };     // SOI + APP0
        jpeg.AddRange(new byte[] { 0xFF, 0xE1, (byte)((exif.Length + 2) >> 8), (byte)(exif.Length + 2) });
        jpeg.AddRange(exif);                                                              // APP1 (EXIF)
        jpeg.AddRange(new byte[] { 0xFF, 0xDA, 0x00, 0x02, 0x11, 0x22, 0xFF, 0xD9 });     // SOS + dados + EOI

        var limpo = MetadadosImagem.Remover(jpeg.ToArray(), ".jpg");

        Assert.DoesNotContain("GPS", Encoding.ASCII.GetString(limpo));
        Assert.Equal(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x04, 0x4A, 0x46, 0xFF, 0xDA, 0x00, 0x02, 0x11, 0x22, 0xFF, 0xD9 }, limpo);
    }

    [Fact]
    public void RemoveTextoDoPng()
    {
        static byte[] Bloco(string tipo, byte[] dados)
        {
            var b = new List<byte>();
            b.AddRange(BitConverter.GetBytes(dados.Length).Reverse());
            b.AddRange(Encoding.ASCII.GetBytes(tipo));
            b.AddRange(dados);
            b.AddRange(new byte[4]); // CRC (não verificado aqui)
            return b.ToArray();
        }
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }
            .Concat(Bloco("IHDR", new byte[13]))
            .Concat(Bloco("tEXt", Encoding.ASCII.GetBytes("Author\0Fulano")))
            .Concat(Bloco("IDAT", new byte[] { 1, 2, 3 }))
            .Concat(Bloco("IEND", Array.Empty<byte>())).ToArray();

        var limpo = Encoding.ASCII.GetString(MetadadosImagem.Remover(png, ".png"));
        Assert.DoesNotContain("Fulano", limpo);
        Assert.Contains("IDAT", limpo);
    }

    [Fact]
    public void JpegCorrompidoERejeitado() =>
        Assert.Throws<RegraNegocioException>(() => MetadadosImagem.Remover(new byte[] { 0xFF, 0xD8, 0xFF, 0xE1, 0xFF, 0xFF }, ".jpg"));

    [Fact]
    public void MascaraDocumentos()
    {
        Assert.Equal("***.982.247-**", ProtecaoDados.MascararCpf("52998224725"));
        Assert.Equal("******78X", ProtecaoDados.MascararRg("12345678X"));
    }
}
