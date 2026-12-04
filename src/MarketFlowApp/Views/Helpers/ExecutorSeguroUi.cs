using System.Diagnostics;
using MarketFlowApp.Infrastructure;
using MySqlConnector;

namespace MarketFlowApp.Views.Helpers;

/// <summary>Centraliza a execução de ações assíncronas da interface e a exibição de falhas.</summary>
internal static class ExecutorSeguroUi
{
    public static async Task ExecutarAsync(Form janela, Func<Task> acao)
    {
        // Desabilita a janela durante a ação para evitar novos cliques. O finally restaura a interação.
        janela.Enabled = false;
        try
        {
            await acao();
        }
        catch (Exception ex)
        {
            MostrarErro(janela, ex);
        }
        finally
        {
            janela.Enabled = true;
        }
    }

    public static void MostrarErro(Form janela, Exception ex)
    {
        // Registra o tipo de erro para diagnóstico e mostra uma mensagem adequada ao usuário.
        Trace.WriteLine($"Falha na interface: {ex.GetType().Name}");
        string mensagem = ex switch
        {
            MySqlException { Number: 1062 } => "Já existe um cadastro com esse código ou nome de usuário.",
            MySqlException erro => BancoDados.Diagnosticar(erro),
            ArgumentException or InvalidOperationException or UnauthorizedAccessException or TimeoutException => ex.Message,
            OverflowException => "A quantidade ou o valor ultrapassa o limite permitido.",
            _ => "Não foi possível concluir a operação."
        };
        MessageBox.Show(janela, mensagem, "MarketFlow", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
