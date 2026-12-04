using MarketFlowApp.Infrastructure;
using MarketFlowApp.Models;
using MySqlConnector;

namespace MarketFlowApp.Repositories;

/// <summary>Consulta e grava contas no banco MySQL.</summary>
public sealed class UsuarioRepository : IUsuarioRepository
{
    private readonly MySqlDataSource _banco;

    public UsuarioRepository(MySqlDataSource banco) => _banco = banco;

    public async Task<bool> ExistemUsuariosAsync()
    {
        await using var conexao = await _banco.OpenConnectionAsync();
        return await ExistemUsuariosAsync(conexao);
    }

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

    public async Task<int?> TentarCriarPrimeiroAdministradorAsync(Usuario usuario)
    {
        if (usuario.Perfil != PerfilUsuario.Administrador)
            throw new ArgumentException("A primeira conta deve ser de administrador.");

        // O bloqueio cobre tanto a conferência da tabela vazia quanto a inserção da primeira conta.
        const string chave = "marketflow_db:primeiro-admin";
        await using var conexao = await _banco.OpenConnectionAsync();
        await BloqueioNomeado.AdquirirAsync(conexao, chave);
        try
        {
            if (await ExistemUsuariosAsync(conexao))
                return null;
            return await InserirAsync(conexao, usuario);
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

    private static async Task<bool> ExistemUsuariosAsync(MySqlConnection conexao)
    {
        await using var cmd = new MySqlCommand("SELECT EXISTS(SELECT 1 FROM usuario)", conexao);
        return Convert.ToBoolean(await cmd.ExecuteScalarAsync());
    }

    // Devolve o ID gerado pelo banco para montar a sessão do primeiro administrador.
    private static async Task<int> InserirAsync(MySqlConnection conexao, Usuario usuario)
    {
        await using var cmd = new MySqlCommand("""
            INSERT INTO usuario(username, senha_hash, perfil) VALUES (@username, @hash, @perfil)
            """, conexao);
        cmd.Parameters.AddWithValue("username", usuario.Username);
        cmd.Parameters.AddWithValue("hash", usuario.SenhaHash);
        cmd.Parameters.AddWithValue("perfil", usuario.Perfil.ToString());
        await cmd.ExecuteNonQueryAsync();
        return checked((int)cmd.LastInsertedId);
    }
}
