using MySqlConnector;

namespace MarketFlowApp.Infrastructure;

/// <summary>Cria a fonte de conexões MySQL e traduz falhas comuns para mensagens da interface.</summary>
public static class BancoDados
{
    public static MySqlDataSource Criar() => new MySqlDataSourceBuilder(ConfiguracaoBanco.Ler()).Build();

    public static async Task TestarConexaoAsync(MySqlDataSource banco)
    {
        // SELECT 1 testa a comunicação com o banco sem depender das tabelas da aplicação.
        await using var cmd = banco.CreateCommand("SELECT 1");
        await cmd.ExecuteScalarAsync();
    }

    public static string Diagnosticar(MySqlException erro) => erro.Number switch
    {
        1044 or 1045 => "Confira o usuário, a senha e as permissões do script 000-setup-banco-usuario.sql.",
        1049 => "Banco marketflow_db ausente. Execute 000-setup-banco-usuario.sql.",
        1146 => "Tabela ausente. Importe o script SQL correspondente à aula no phpMyAdmin.",
        1062 => "Já existe um cadastro com esse código ou nome de usuário.",
        0 or 1042 => "Inicie MySQL no painel do XAMPP e confira se a porta configurada corresponde à do painel (padrão 3306).",
        _ => $"O MySQL não concluiu a operação. Código {erro.Number}."
    };
}
