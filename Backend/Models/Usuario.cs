using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Backend.Models;

/// <summary>
/// Conta de acesso ao sistema. Cada usuário enxerga apenas as próprias pessoas e transações.
/// </summary>
public class Usuario
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string NomeCompleto { get; set; } = string.Empty;

    /// <summary>E-mail sempre armazenado em minúsculas (único).</summary>
    [Required, StringLength(254)]
    public string Email { get; set; } = string.Empty;

    /// <summary>Hash da senha (PBKDF2). Nulo para contas criadas apenas com Google/Microsoft.</summary>
    [JsonIgnore]
    public string? SenhaHash { get; set; }

    // CPF, RG e telefone são gravados CRIPTOGRAFADOS no banco (ver ProtecaoDados / AppDbContext).

    /// <summary>CPF somente com dígitos.</summary>
    [Required]
    public string Cpf { get; set; } = string.Empty;

    /// <summary>HMAC-SHA256 do CPF: garante CPF único sem precisar ler o CPF em claro.</summary>
    [JsonIgnore, StringLength(64)]
    public string? CpfHash { get; set; }

    [Required]
    public string Rg { get; set; } = string.Empty;

    /// <summary>Telefone somente com dígitos (DDD + número).</summary>
    [Required]
    public string Telefone { get; set; } = string.Empty;

    public DateOnly DataNascimento { get; set; }

    /// <summary>Nome do arquivo da foto de perfil dentro de Uploads/fotos.</summary>
    [StringLength(100)]
    public string? FotoPerfil { get; set; }

    // ---- Autenticação em dois fatores (TOTP) ----
    public bool DoisFatoresAtivo { get; set; }

    /// <summary>Segredo TOTP (criptografado no banco).</summary>
    [JsonIgnore]
    public string? DoisFatoresSegredo { get; set; }

    /// <summary>Segredo gerado mas ainda não confirmado pelo usuário (criptografado no banco).</summary>
    [JsonIgnore]
    public string? DoisFatoresSegredoPendente { get; set; }

    /// <summary>Último intervalo TOTP aceito (impede reutilizar o mesmo código).</summary>
    [JsonIgnore]
    public long DoisFatoresUltimoPasso { get; set; }

    /// <summary>Hashes dos códigos de recuperação, separados por ';'.</summary>
    [JsonIgnore]
    public string? CodigosRecuperacao { get; set; }

    // ---- Login social ----
    [JsonIgnore, StringLength(255)]
    public string? GoogleId { get; set; }

    [JsonIgnore, StringLength(255)]
    public string? MicrosoftId { get; set; }

    // ---- Proteção contra força bruta ----
    [JsonIgnore]
    public int TentativasFalhas { get; set; }

    [JsonIgnore]
    public DateTime? BloqueadoAte { get; set; }

    /// <summary>
    /// Perfil de acesso: "Usuario" (padrão) ou "Administrador". Só é alterado por outro administrador
    /// ou pela linha de comando no servidor (dotnet run -- --promover-admin email).
    /// </summary>
    [StringLength(20)]
    public string Perfil { get; set; } = Perfis.Usuario;

    /// <summary>Conta bloqueada por um administrador (não consegue entrar até ser desbloqueada).</summary>
    public bool Bloqueado { get; set; }

    /// <summary>
    /// Versão da sessão gravada no token. Incrementada ao trocar senha, alterar 2FA ou "sair de todos os
    /// dispositivos", o que invalida imediatamente todos os tokens emitidos antes.
    /// </summary>
    [JsonIgnore]
    public int VersaoSessao { get; set; }

    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    [JsonIgnore]
    public List<Pessoa> Pessoas { get; set; } = new();
}
