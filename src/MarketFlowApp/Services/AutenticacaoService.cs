using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Repositories;
using Microsoft.AspNetCore.Identity;

namespace MarketFlowApp.Services;

/// <summary>Valida credenciais, cria contas e devolve os dados da sessão autenticada.</summary>
public sealed class AutenticacaoService
{
    private const int TamanhoMinimoSenha = 6;
    private const int TamanhoMaximoSenha = 128;

    private readonly IUsuarioRepository _usuarios;
    private readonly PasswordHasher<string> _hasher = new();

    public AutenticacaoService(IUsuarioRepository usuarios) => _usuarios = usuarios;

    public async Task<bool> PrimeiroAcessoAsync() => !await _usuarios.ExistemUsuariosAsync();

    public async Task<SessaoUsuario?> EntrarAsync(string username, string senha)
    {
        if (senha.Length is < TamanhoMinimoSenha or > TamanhoMaximoSenha)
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

        // Um login válido também permite migrar um hash antigo para o padrão atual da biblioteca.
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

    public async Task<SessaoUsuario?> PrepararAdministradorAsync(string username, string senha)
    {
        var usuario = CriarUsuario(username, senha, PerfilUsuario.Administrador);
        // O repositório garante que só a primeira solicitação bem-sucedida cria a conta inicial.
        int? id = await _usuarios.TentarCriarPrimeiroAdministradorAsync(usuario);
        return id is int idCriado ? new SessaoUsuario(idCriado, usuario.Username, usuario.Perfil) : null;
    }

    private Usuario CriarUsuario(string username, string senha, PerfilUsuario perfil)
    {
        username = Usuario.NormalizarUsername(username);
        if (senha.Length is < TamanhoMinimoSenha or > TamanhoMaximoSenha)
            throw new ArgumentException($"Use uma senha de {TamanhoMinimoSenha} a {TamanhoMaximoSenha} caracteres.");
        // O PasswordHasher gera um salt e o inclui no valor que será guardado com o hash.
        return new Usuario(0, username, _hasher.HashPassword(username, senha), perfil);
    }
}
