using MarketFlowApp.Models;

namespace MarketFlowApp.Repositories;

public interface IUsuarioRepository
{
    Task<Usuario?> BuscarAsync(string username);
    Task CriarAsync(Usuario usuario);
    Task CriarPrimeiroAdministradorAsync(Usuario usuario);
    Task AtualizarHashAsync(Usuario usuario);
}
