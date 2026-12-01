using Backend.Data;
using Backend.Models;

namespace Backend.Services;

public interface IFotoPerfilService
{
    Task<Usuario> SalvarAsync(int usuarioId, IFormFile? arquivo);
    Task<Usuario> RemoverAsync(int usuarioId);
    void ExcluirArquivo(string? nomeArquivo);
    string? CaminhoArquivo(string? nomeArquivo);
}

/// <summary>
/// Armazena fotos de perfil em disco (Uploads/fotos, fora de qualquer pasta pública), com nome aleatório.
/// O conteúdo é validado pela assinatura do arquivo (não apenas pela extensão) para aceitar somente
/// JPEG, PNG e WEBP, e os metadados (EXIF/GPS) são removidos antes de gravar.
/// </summary>
public class FotoPerfilService : IFotoPerfilService
{
    public const string Pasta = "fotos";
    public const long TamanhoMaximo = 2 * 1024 * 1024; // 2 MB

    private readonly AppDbContext _db;
    private readonly string _pasta;

    public FotoPerfilService(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _pasta = CaminhoPasta(env);
        Directory.CreateDirectory(_pasta);
    }

    public static string CaminhoPasta(IWebHostEnvironment env) => Path.Combine(env.ContentRootPath, "Uploads", Pasta);

    public async Task<Usuario> SalvarAsync(int usuarioId, IFormFile? arquivo)
    {
        if (arquivo == null || arquivo.Length == 0)
            throw new RegraNegocioException("Selecione uma imagem.");
        if (arquivo.Length > TamanhoMaximo)
            throw new RegraNegocioException("A imagem deve ter no máximo 2 MB.");

        var usuario = await _db.Usuarios.FindAsync(usuarioId)
            ?? throw new RegraNegocioException("Usuário não encontrado.", StatusCodes.Status404NotFound);

        await using var memoria = new MemoryStream();
        await arquivo.CopyToAsync(memoria);
        var bytes = memoria.ToArray();
        var extensao = DetectarExtensao(bytes)
            ?? throw new RegraNegocioException("Formato não suportado. Envie uma imagem JPG, PNG ou WEBP.");

        bytes = Backend.Utils.MetadadosImagem.Remover(bytes, extensao);

        var nome = $"{Guid.NewGuid():N}{extensao}";
        await File.WriteAllBytesAsync(Path.Combine(_pasta, nome), bytes);

        var anterior = usuario.FotoPerfil;
        usuario.FotoPerfil = nome;
        await _db.SaveChangesAsync();
        ExcluirArquivo(anterior);
        return usuario;
    }

    public async Task<Usuario> RemoverAsync(int usuarioId)
    {
        var usuario = await _db.Usuarios.FindAsync(usuarioId)
            ?? throw new RegraNegocioException("Usuário não encontrado.", StatusCodes.Status404NotFound);
        var anterior = usuario.FotoPerfil;
        usuario.FotoPerfil = null;
        await _db.SaveChangesAsync();
        ExcluirArquivo(anterior);
        return usuario;
    }

    public string? CaminhoArquivo(string? nomeArquivo)
    {
        if (string.IsNullOrEmpty(nomeArquivo)) return null;
        // GetFileName impede path traversal ("../") mesmo que o valor no banco seja adulterado
        var caminho = Path.Combine(_pasta, Path.GetFileName(nomeArquivo));
        return File.Exists(caminho) ? caminho : null;
    }

    public void ExcluirArquivo(string? nomeArquivo)
    {
        if (string.IsNullOrEmpty(nomeArquivo)) return;
        var caminho = Path.Combine(_pasta, Path.GetFileName(nomeArquivo));
        if (File.Exists(caminho)) File.Delete(caminho);
    }

    private static string? DetectarExtensao(byte[] b)
    {
        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return ".jpg";
        if (b.Length >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47 &&
            b[4] == 0x0D && b[5] == 0x0A && b[6] == 0x1A && b[7] == 0x0A) return ".png";
        if (b.Length >= 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' &&
            b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return ".webp";
        return null;
    }
}
