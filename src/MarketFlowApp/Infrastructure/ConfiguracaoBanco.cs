using System.Text.Json;
using MySqlConnector;

namespace MarketFlowApp.Infrastructure;

/// <summary>Carrega e valida a configuração da conexão com o banco.</summary>
public static class ConfiguracaoBanco
{
    public static string Ler() => Ler(AppContext.BaseDirectory, Environment.GetEnvironmentVariable("MARKETFLOW_DB"));

    public static string Ler(string pasta, string? variavel)
    {
        // A variável de ambiente tem prioridade. Quando está vazia, procura o arquivo local na pasta indicada.
        var conexao = variavel;
        if (string.IsNullOrWhiteSpace(conexao))
        {
            var caminho = Path.Combine(pasta, "appsettings.local.json");
            if (!File.Exists(caminho))
                throw new InvalidOperationException("Copie appsettings.example.json para appsettings.local.json e configure a senha, ou defina MARKETFLOW_DB.");
            try
            {
                using var json = JsonDocument.Parse(File.ReadAllText(caminho));
                conexao = json.RootElement.GetProperty("ConnectionStrings").GetProperty("MarketFlow").GetString();
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or IOException or UnauthorizedAccessException)
            {
                throw new InvalidOperationException("Confira o arquivo appsettings.local.json e a chave ConnectionStrings.MarketFlow.");
            }
        }

        if (string.IsNullOrWhiteSpace(conexao))
            throw new InvalidOperationException("Preencha a conexão do MarketFlow.");
        try
        {
            // O conector marca as datas lidas como UTC e conta linhas encontradas pelo UPDATE,
            // inclusive quando os valores gravados são iguais aos anteriores.
            var opcoes = new MySqlConnectionStringBuilder(conexao)
            {
                DateTimeKind = MySqlDateTimeKind.Utc,
                UseAffectedRows = false
            };
            return opcoes.ConnectionString;
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
        {
            throw new InvalidOperationException("A configuração da conexão MySQL é inválida. Confira a sintaxe e a porta.");
        }
    }
}
