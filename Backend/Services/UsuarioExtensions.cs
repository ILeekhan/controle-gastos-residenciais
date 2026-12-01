using Backend.Dtos;
using Backend.Models;

namespace Backend.Services;

public static class UsuarioExtensions
{
    /// <summary>
    /// Dados devolvidos ao próprio usuário. CPF e RG saem mascarados (minimização de dados - LGPD):
    /// mesmo que uma resposta vaze (log, cache, extensão do navegador), os documentos não ficam expostos.
    /// </summary>
    public static UsuarioResponse ParaResposta(this Usuario u) => new(
        u.Id,
        u.NomeCompleto,
        u.Email,
        ProtecaoDados.MascararCpf(u.Cpf),
        ProtecaoDados.MascararRg(u.Rg),
        u.Telefone,
        u.DataNascimento,
        // A foto só é servida para o usuário autenticado; o parâmetro "v" apenas evita cache antigo ao trocar a foto
        u.FotoPerfil == null ? null : $"/api/Usuarios/me/foto?v={Path.GetFileNameWithoutExtension(u.FotoPerfil)[..8]}",
        u.DoisFatoresAtivo,
        u.SenhaHash != null,
        u.GoogleId != null,
        u.MicrosoftId != null,
        u.Perfil == Perfis.Administrador);
}
