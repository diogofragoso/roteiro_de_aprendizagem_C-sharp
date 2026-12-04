namespace MarketFlowApp.Models;

/// <summary>Representa uma conta com o nome normalizado, o hash da senha e o perfil de acesso.</summary>
public sealed class Usuario : EntidadeBase
{
    public Usuario(int id, string username, string senhaHash, PerfilUsuario perfil) : base(id)
    {
        username = NormalizarUsername(username);
        ArgumentException.ThrowIfNullOrWhiteSpace(senhaHash);
        if (!Enum.IsDefined(perfil))
            throw new ArgumentException("Perfil inválido.", nameof(perfil));

        Username = username;
        SenhaHash = senhaHash;
        Perfil = perfil;
    }

    public string Username { get; private set; }
    public string SenhaHash { get; private set; }
    public PerfilUsuario Perfil { get; private set; }

    public static string NormalizarUsername(string username)
    {
        // Usa a mesma forma do nome de usuário ao cadastrar e ao procurar uma conta no login.
        username = username.Trim().ToLowerInvariant();
        if (username.Length is < 3 or > 50 || username.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '.'))
            throw new ArgumentException("Usuário: use de 3 a 50 letras sem acentos, números ou ponto.");
        return username;
    }

    public void AtualizarHash(string senhaHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(senhaHash);
        SenhaHash = senhaHash;
    }
}
