namespace Backend.Dtos;

public record RegistroRequest(
    string? NomeCompleto,
    string? Email,
    string? Senha,
    string? ConfirmacaoSenha,
    string? Cpf,
    string? Rg,
    string? Telefone,
    DateOnly? DataNascimento);

public record LoginRequest(string? Email, string? Senha);

/// <summary>Provedor: "google" ou "microsoft". IdToken: token OpenID Connect recebido no navegador.</summary>
public record LoginSocialRequest(string? Provedor, string? IdToken);

public record CompletarCadastroSocialRequest(
    string? TokenCadastro,
    string? NomeCompleto,
    string? Cpf,
    string? Rg,
    string? Telefone,
    DateOnly? DataNascimento);

public record VerificarDoisFatoresRequest(string? TokenTemporario, string? Codigo);

public record CodigoRequest(string? Codigo);

public record DesativarDoisFatoresRequest(string? Codigo);

public record AtualizarPerfilRequest(string? NomeCompleto, string? Telefone);

public record AlterarSenhaRequest(string? SenhaAtual, string? NovaSenha, string? ConfirmacaoSenha);

public record UsuarioResponse(
    int Id,
    string NomeCompleto,
    string Email,
    string Cpf,
    string Rg,
    string Telefone,
    DateOnly DataNascimento,
    string? FotoUrl,
    bool DoisFatoresAtivo,
    bool PossuiSenha,
    bool VinculadoGoogle,
    bool VinculadoMicrosoft,
    bool Administrador);

/// <summary>
/// Resposta única dos fluxos de login. Apenas um dos cenários é preenchido:
/// - Usuario (token no cookie): login concluído;
/// - RequerDoisFatores + TokenTemporario: falta o código do autenticador;
/// - RequerCadastro + TokenCadastro: conta social nova, falta completar CPF/RG/telefone/nascimento.
/// </summary>
public record AuthResponse
{
    /// <summary>
    /// Token de acesso. NUNCA é enviado no corpo da resposta: o controller o grava em um cookie httpOnly,
    /// inacessível a JavaScript (protege contra roubo de sessão via XSS).
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? Token { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public DateTime? ExpiraEm { get; init; }
    public UsuarioResponse? Usuario { get; init; }

    public bool RequerDoisFatores { get; init; }
    public string? TokenTemporario { get; init; }

    public bool RequerCadastro { get; init; }
    public string? TokenCadastro { get; init; }
    public string? NomeSugerido { get; init; }
    public string? EmailSocial { get; init; }
}

public record ConfigurarDoisFatoresResponse(string Segredo, string OtpAuthUri);

public record CodigosRecuperacaoResponse(IReadOnlyList<string> CodigosRecuperacao);
