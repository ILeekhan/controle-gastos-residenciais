using System.Text.RegularExpressions;

namespace Backend.Utils;

/// <summary>
/// Validações de documentos e dados pessoais brasileiros.
/// </summary>
public static partial class Validadores
{
    public const int IdadeMinimaConta = 18;

    public static string SomenteDigitos(string? valor) =>
        new string((valor ?? string.Empty).Where(char.IsDigit).ToArray());

    /// <summary>Valida CPF pelos dígitos verificadores. Aceita com ou sem máscara.</summary>
    public static bool CpfValido(string? cpf)
    {
        var d = SomenteDigitos(cpf);
        if (d.Length != 11) return false;
        if (d.Distinct().Count() == 1) return false; // 000.000.000-00, 111..., etc.

        int Digito(int tamanho)
        {
            var soma = 0;
            for (var i = 0; i < tamanho; i++)
                soma += (d[i] - '0') * (tamanho + 1 - i);
            var resto = soma % 11;
            return resto < 2 ? 0 : 11 - resto;
        }

        return Digito(9) == d[9] - '0' && Digito(10) == d[10] - '0';
    }

    /// <summary>
    /// RG não tem formato nacional único: aceita de 5 a 14 caracteres entre dígitos e a letra X
    /// (dígito verificador usado em alguns estados), ignorando pontos, traços e espaços.
    /// </summary>
    public static string NormalizarRg(string? rg) =>
        new string((rg ?? string.Empty).ToUpperInvariant().Where(c => char.IsDigit(c) || c == 'X').ToArray());

    public static bool RgValido(string? rg)
    {
        var n = NormalizarRg(rg);
        if (n.Length < 5 || n.Length > 14) return false;
        // 'X' só pode aparecer como último caractere (dígito verificador)
        var semUltimo = n[..^1];
        return !semUltimo.Contains('X') && n.Distinct().Count() > 1;
    }

    /// <summary>Telefone brasileiro: DDD (11–99) + 8 dígitos (fixo) ou 9 dígitos começando com 9 (celular).</summary>
    public static bool TelefoneValido(string? telefone)
    {
        var d = SomenteDigitos(telefone);
        if (d.StartsWith("55") && d.Length is 12 or 13) d = d[2..]; // remove código do país
        if (d.Length is not (10 or 11)) return false;
        if (d[0] == '0' || d[1] == '0') return false; // DDDs válidos vão de 11 a 99
        if (d.Length == 11 && d[2] != '9') return false;
        if (d.Length == 10 && d[2] is '0' or '1') return false;
        return true;
    }

    public static string NormalizarTelefone(string? telefone)
    {
        var d = SomenteDigitos(telefone);
        return d.StartsWith("55") && d.Length is 12 or 13 ? d[2..] : d;
    }

    public static int CalcularIdade(DateOnly nascimento, DateOnly hoje)
    {
        var idade = hoje.Year - nascimento.Year;
        if (nascimento > hoje.AddYears(-idade)) idade--;
        return idade;
    }

    /// <summary>Retorna a mensagem de erro, ou null se a data de nascimento é válida para criar conta.</summary>
    public static string? ValidarNascimentoConta(DateOnly? nascimento)
    {
        if (nascimento is null) return "A data de nascimento é obrigatória.";
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        if (nascimento > hoje) return "A data de nascimento não pode estar no futuro.";
        var idade = CalcularIdade(nascimento.Value, hoje);
        if (idade > 120) return "Informe uma data de nascimento válida.";
        if (idade < IdadeMinimaConta) return "É necessário ter 18 anos ou mais para criar uma conta.";
        return null;
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();

    public static bool EmailValido(string? email) =>
        !string.IsNullOrWhiteSpace(email) && email.Length <= 254 && EmailRegex().IsMatch(email);

    /// <summary>Retorna a mensagem de erro, ou null se a senha atende à política.</summary>
    public static string? ValidarSenha(string? senha)
    {
        if (string.IsNullOrEmpty(senha) || senha.Length < 8)
            return "A senha deve ter pelo menos 8 caracteres.";
        if (senha.Length > 128)
            return "A senha deve ter no máximo 128 caracteres.";
        if (!senha.Any(char.IsUpper) || !senha.Any(char.IsLower) || !senha.Any(char.IsDigit) || senha.All(char.IsLetterOrDigit))
            return "A senha deve conter letra maiúscula, letra minúscula, número e caractere especial.";
        return null;
    }
}
