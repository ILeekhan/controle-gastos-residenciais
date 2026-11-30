using System.Security.Claims;

namespace Backend.Utils;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Id do usuário autenticado (claim 'sub' do JWT).</summary>
    public static int ObterUsuarioId(this ClaimsPrincipal user)
    {
        var valor = user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(valor, out var id)
            ? id
            : throw new UnauthorizedAccessException("Usuário não autenticado.");
    }
}
