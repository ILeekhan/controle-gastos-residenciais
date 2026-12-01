using System.ComponentModel.DataAnnotations;

namespace Backend.Models;

/// <summary>
/// Trilha de auditoria das ações administrativas: quem fez, o quê, em qual conta e quando.
/// Não guarda dados pessoais além do id e do e-mail do alvo.
/// </summary>
public class RegistroAuditoria
{
    public int Id { get; set; }

    public DateTime DataHora { get; set; } = DateTime.UtcNow;

    /// <summary>Administrador que executou a ação (nulo quando feita pela linha de comando no servidor).</summary>
    public int? AdminId { get; set; }

    [StringLength(254)]
    public string AdminEmail { get; set; } = string.Empty;

    [Required, StringLength(40)]
    public string Acao { get; set; } = string.Empty;

    public int? UsuarioAlvoId { get; set; }

    [StringLength(254)]
    public string? UsuarioAlvoEmail { get; set; }

    [StringLength(45)]
    public string? Ip { get; set; }
}
