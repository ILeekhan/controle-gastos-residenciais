using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Backend.Services;

/// <summary>Converte <see cref="RegraNegocioException"/> em resposta { mensagem } sem registrar como erro do servidor.</summary>
public class RegraNegocioFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not RegraNegocioException ex) return;
        context.Result = new ObjectResult(new { Mensagem = ex.Message }) { StatusCode = ex.StatusCode };
        context.ExceptionHandled = true;
    }
}
