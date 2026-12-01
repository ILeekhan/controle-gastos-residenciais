namespace Backend.Services;

/// <summary>
/// Erro de validação ou regra de negócio que deve chegar ao usuário como mensagem legível.
/// É convertido em resposta HTTP { mensagem } pelo tratador configurado no Program.cs.
/// </summary>
public class RegraNegocioException : Exception
{
    public int StatusCode { get; }

    public RegraNegocioException(string mensagem, int statusCode = StatusCodes.Status400BadRequest)
        : base(mensagem)
    {
        StatusCode = statusCode;
    }
}
