using MarketFlowApp.Models;
using MarketFlowApp.Repositories;

namespace MarketFlowApp.Verificacoes.Fakes;

internal sealed class FakeUsuarioRepository : IUsuarioRepository
{
    private readonly Dictionary<string, Usuario> _usuarios = new(StringComparer.Ordinal);

    public Task<Usuario?> BuscarAsync(string username) =>
        Task.FromResult(_usuarios.GetValueOrDefault(username));

    public Task CriarAsync(Usuario usuario)
    {
        var persistido = new Usuario(_usuarios.Count + 1, usuario.Username, usuario.SenhaHash, usuario.Perfil);
        _usuarios.Add(usuario.Username, persistido);
        return Task.CompletedTask;
    }

    public Task CriarPrimeiroAdministradorAsync(Usuario usuario)
    {
        if (_usuarios.Count > 0)
            throw new InvalidOperationException("Já existe um usuário.");
        return CriarAsync(usuario);
    }

    public Task AtualizarHashAsync(Usuario usuario)
    {
        _usuarios[usuario.Username].AtualizarHash(usuario.SenhaHash);
        return Task.CompletedTask;
    }
}
