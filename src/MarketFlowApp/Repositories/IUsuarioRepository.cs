using MarketFlowApp.Models;

namespace MarketFlowApp.Repositories;

public interface IUsuarioRepository
{
    Task<bool> ExistemUsuariosAsync();
    Task<Usuario?> BuscarAsync(string username);
    Task CriarAsync(Usuario usuario);
    Task<int?> TentarCriarPrimeiroAdministradorAsync(Usuario usuario);
    Task AtualizarHashAsync(Usuario usuario);
}
