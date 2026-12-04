using MarketFlowApp.Models;
using MarketFlowApp.Repositories;

namespace MarketFlowApp.Verificacoes.Fakes;

/// <summary>Simula o armazenamento de usuários, atribuindo IDs para os testes de autenticação.</summary>
internal sealed class FakeUsuarioRepository : IUsuarioRepository
{
    private readonly Dictionary<string, Usuario> _usuarios = new(StringComparer.Ordinal);

    public Task<bool> ExistemUsuariosAsync() => Task.FromResult(_usuarios.Count > 0);

    public Task<Usuario?> BuscarAsync(string username) =>
        Task.FromResult(_usuarios.GetValueOrDefault(username));

    public Task CriarAsync(Usuario usuario)
    {
        var persistido = new Usuario(_usuarios.Count + 1, usuario.Username, usuario.SenhaHash, usuario.Perfil);
        _usuarios.Add(usuario.Username, persistido);
        return Task.CompletedTask;
    }

    public async Task<int?> TentarCriarPrimeiroAdministradorAsync(Usuario usuario)
    {
        if (_usuarios.Count > 0)
            return null;
        await CriarAsync(usuario);
        return _usuarios[usuario.Username].Id;
    }

    public Task AtualizarHashAsync(Usuario usuario)
    {
        _usuarios[usuario.Username].AtualizarHash(usuario.SenhaHash);
        return Task.CompletedTask;
    }
}
