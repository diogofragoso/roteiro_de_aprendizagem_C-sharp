using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Repositories;
using Microsoft.AspNetCore.Identity;

namespace MarketFlowApp.Services;

public sealed class AutenticacaoService
{
    private readonly IUsuarioRepository _usuarios;
    private readonly PasswordHasher<string> _hasher = new();

    public AutenticacaoService(IUsuarioRepository usuarios) => _usuarios = usuarios;

    public async Task<SessaoUsuario?> EntrarAsync(string username, string senha)
    {
        if (senha.Length is < 12 or > 128)
            return null;

        try
        {
            username = Usuario.NormalizarUsername(username);
        }
        catch (ArgumentException)
        {
            return null;
        }

        var usuario = await _usuarios.BuscarAsync(username);
        if (usuario is null)
            return null;
        var resultado = _hasher.VerifyHashedPassword(usuario.Username, usuario.SenhaHash, senha);
        if (resultado == PasswordVerificationResult.Failed)
            return null;

        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.AtualizarHash(_hasher.HashPassword(usuario.Username, senha));
            await _usuarios.AtualizarHashAsync(usuario);
        }
        return new SessaoUsuario(usuario.Id, usuario.Username, usuario.Perfil);
    }

    public Task CriarAsync(SessaoUsuario administrador, string username, string senha, PerfilUsuario perfil)
    {
        AutorizacaoService.ExigirAdministrador(administrador);
        return _usuarios.CriarAsync(CriarUsuario(username, senha, perfil));
    }

    public Task PrepararAdministradorAsync(string username, string senha) =>
        _usuarios.CriarPrimeiroAdministradorAsync(CriarUsuario(username, senha, PerfilUsuario.Administrador));

    private Usuario CriarUsuario(string username, string senha, PerfilUsuario perfil)
    {
        username = Usuario.NormalizarUsername(username);
        if (senha.Length is < 12 or > 128)
            throw new ArgumentException("Use uma senha de 12 a 128 caracteres.");
        return new Usuario(0, username, _hasher.HashPassword(username, senha), perfil);
    }
}
