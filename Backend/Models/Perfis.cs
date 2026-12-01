namespace Backend.Models;

public static class Perfis
{
    public const string Usuario = "Usuario";
    public const string Administrador = "Administrador";

    /// <summary>Política de autorização do painel: administrador COM verificação em duas etapas ativa.</summary>
    public const string PoliticaAdmin = "AdminCom2FA";

    public const string ClaimPerfil = "perfil";
    public const string ClaimDoisFatores = "dois_fatores";
}
