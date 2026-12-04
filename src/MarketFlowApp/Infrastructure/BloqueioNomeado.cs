using System.Diagnostics;
using MySqlConnector;

namespace MarketFlowApp.Infrastructure;

/// <summary>Coordena operações concorrentes com um bloqueio MySQL associado à conexão.</summary>
internal static class BloqueioNomeado
{
    public static async Task AdquirirAsync(MySqlConnection conexao, string chave)
    {
        try
        {
            // Duas conexões que pedem a mesma chave executam essa parte do fluxo uma de cada vez.
            await using var cmd = new MySqlCommand("SELECT GET_LOCK(@chave, 10)", conexao);
            cmd.Parameters.AddWithValue("chave", chave);
            if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) != 1)
                throw new TimeoutException("A operação está em andamento em outra conexão. Tente novamente.");
        }
        catch
        {
            // A conexão pode ter perdido a resposta depois de adquirir o bloqueio.
            MySqlConnection.ClearPool(conexao);
            throw;
        }
    }

    public static async Task LiberarAsync(MySqlConnection conexao, string chave)
    {
        try
        {
            await using var cmd = new MySqlCommand("SELECT RELEASE_LOCK(@chave)", conexao);
            cmd.Parameters.AddWithValue("chave", chave);
            if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) != 1)
                MySqlConnection.ClearPool(conexao);
        }
        catch (Exception ex)
        {
            // Descarte a conexão física sem encobrir o resultado da transação.
            Trace.WriteLine($"Falha ao liberar o bloqueio: {ex.GetType().Name}");
            MySqlConnection.ClearPool(conexao);
        }
    }
}
