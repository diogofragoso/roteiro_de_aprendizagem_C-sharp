using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;

namespace MarketFlowApp.Services;

public static class AutorizacaoService
{
    public static void ExigirAdministrador(SessaoUsuario sessao)
    {
        if (sessao.Perfil != PerfilUsuario.Administrador)
            throw new UnauthorizedAccessException("Esta operação exige um administrador.");
    }

    public static void ExigirCaixa(SessaoUsuario sessao)
    {
        if (sessao.Perfil != PerfilUsuario.Caixa)
            throw new UnauthorizedAccessException("Esta operação exige um operador de caixa.");
    }
}
