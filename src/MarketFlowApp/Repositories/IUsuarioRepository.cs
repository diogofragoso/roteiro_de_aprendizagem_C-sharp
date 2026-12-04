using MarketFlowApp.Models;

namespace MarketFlowApp.Repositories;

/// <summary>Define as operações de persistência de contas usadas na autenticação.</summary>
public interface IUsuarioRepository
{
    Task<bool> ExistemUsuariosAsync();
    Task<Usuario?> BuscarAsync(string username);
    Task CriarAsync(Usuario usuario);
    // Devolve o ID da conta inicial criada ou null quando já existe um usuário.
    Task<int?> TentarCriarPrimeiroAdministradorAsync(Usuario usuario);
    Task AtualizarHashAsync(Usuario usuario);
}
