using MarketFlowApp.Infrastructure;
using MarketFlowApp.Models;
using MySqlConnector;

namespace MarketFlowApp.Repositories;

public sealed class UsuarioRepository : IUsuarioRepository
{
    private readonly MySqlDataSource _banco;

    public UsuarioRepository(MySqlDataSource banco) => _banco = banco;

    public async Task<Usuario?> BuscarAsync(string username)
    {
        await using var conexao = await _banco.OpenConnectionAsync();
        await using var cmd = conexao.CreateCommand();
        cmd.CommandText = """
            SELECT id, username, senha_hash, perfil FROM usuario WHERE username = @username
            """;
        cmd.Parameters.AddWithValue("username", username);
        await using var leitor = await cmd.ExecuteReaderAsync();
        if (!await leitor.ReadAsync())
            return null;
        return new Usuario(leitor.GetInt32(0), leitor.GetString(1), leitor.GetString(2),
            Enum.Parse<PerfilUsuario>(leitor.GetString(3)));
    }

    public async Task CriarAsync(Usuario usuario)
    {
        await using var conexao = await _banco.OpenConnectionAsync();
        await InserirAsync(conexao, usuario);
    }

    public async Task CriarPrimeiroAdministradorAsync(Usuario usuario)
    {
        if (usuario.Perfil != PerfilUsuario.Administrador)
            throw new ArgumentException("A primeira conta deve ser de administrador.");

        const string chave = "marketflow_db:primeiro-admin";
        await using var conexao = await _banco.OpenConnectionAsync();
        await BloqueioNomeado.AdquirirAsync(conexao, chave);
        try
        {
            await using var consulta = new MySqlCommand("SELECT EXISTS(SELECT 1 FROM usuario)", conexao);
            if (Convert.ToBoolean(await consulta.ExecuteScalarAsync()))
                throw new InvalidOperationException("A preparação exige a tabela de usuários vazia.");
            await InserirAsync(conexao, usuario);
        }
        finally
        {
            await BloqueioNomeado.LiberarAsync(conexao, chave);
        }
    }

    public async Task AtualizarHashAsync(Usuario usuario)
    {
        await using var conexao = await _banco.OpenConnectionAsync();
        await using var cmd = conexao.CreateCommand();
        cmd.CommandText = "UPDATE usuario SET senha_hash = @hash WHERE id = @id";
        cmd.Parameters.AddWithValue("hash", usuario.SenhaHash);
        cmd.Parameters.AddWithValue("id", usuario.Id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task InserirAsync(MySqlConnection conexao, Usuario usuario)
    {
        await using var cmd = new MySqlCommand("""
            INSERT INTO usuario(username, senha_hash, perfil) VALUES (@username, @hash, @perfil)
            """, conexao);
        cmd.Parameters.AddWithValue("username", usuario.Username);
        cmd.Parameters.AddWithValue("hash", usuario.SenhaHash);
        cmd.Parameters.AddWithValue("perfil", usuario.Perfil.ToString());
        await cmd.ExecuteNonQueryAsync();
    }
}
