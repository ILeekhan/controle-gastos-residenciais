using Backend.Dtos;
using Backend.Models;

namespace Backend.Services;

public static class UsuarioExtensions
{
    public static UsuarioResponse ParaResposta(this Usuario u) => new(
        u.Id,
        u.NomeCompleto,
        u.Email,
        u.Cpf,
        u.Rg,
        u.Telefone,
        u.DataNascimento,
        u.FotoPerfil == null ? null : $"/{FotoPerfilService.PastaPublica}/{u.FotoPerfil}",
        u.DoisFatoresAtivo,
        u.SenhaHash != null,
        u.GoogleId != null,
        u.MicrosoftId != null);
}
