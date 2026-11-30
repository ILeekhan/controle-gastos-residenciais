using System;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Backend.Models;

public class Transacao
{
    [Key]
    public int Id { get; set; }

    // 0 = Receita | 1 = Despesa (igual ao Frontend)
    [Range(0, 1, ErrorMessage = "Tipo inválido. Use 0 para Receita ou 1 para Despesa.")]
    public int Tipo { get; set; }

    [Range(typeof(decimal), "0.01", "999999999", ErrorMessage = "O valor da transação deve ser maior que zero.")]
    public decimal Valor { get; set; }

    [StringLength(100, MinimumLength = 1, ErrorMessage = "A descrição deve ter no máximo 100 caracteres.")]
    public string? Descricao { get; set; }

    public DateTime DataHora { get; set; } = DateTime.UtcNow;

    public int PessoaId { get; set; }

    [JsonIgnore]
    public Pessoa? Pessoa { get; set; }
}
