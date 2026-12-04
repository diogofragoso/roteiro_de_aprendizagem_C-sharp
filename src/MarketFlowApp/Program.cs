using System.Diagnostics;
using System.Globalization;
using MarketFlowApp.Infrastructure;
using MarketFlowApp.Models;
using MarketFlowApp.Repositories;
using MarketFlowApp.Services;
using MarketFlowApp.Views;

namespace MarketFlowApp;

internal static class Program
{
    // O Windows Forms usa o modelo STA na thread principal da interface.
    [STAThread]
    private static void Main(string[] args)
    {
        // A cultura brasileira define a formatação padrão de valores e datas.
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("pt-BR");
        ApplicationConfiguration.Initialize();

        try
        {
            // Monta as dependências do aplicativo. Os serviços recebem os repositórios que acessam o banco.
            using var banco = BancoDados.Criar();
            var usuarios = new UsuarioRepository(banco);
            var produtos = new ProdutoRepository(banco);
            var autenticacao = new AutenticacaoService(usuarios);
            var produtoService = new ProdutoService(produtos);
            var vendaService = new VendaService(new VendaRepository(banco), produtos);

            // Este modo de laboratório abre apenas a preparação do primeiro administrador.
            if (args.Contains("--preparar-admin"))
            {
                using var preparacao = new FormLogin(autenticacao, apenasPreparacao: true);
                preparacao.ShowDialog();
                return;
            }

            // Ao fechar a janela do perfil, o laço volta ao login para permitir a troca de usuário.
            while (true)
            {
                using var login = new FormLogin(autenticacao);
                if (login.ShowDialog() != DialogResult.OK || login.SessaoAutenticada is not { } sessao)
                    return;

                // Este modo abre diretamente o cadastro de contas após autenticar um administrador.
                if (args.Contains("--preparar-caixa"))
                {
                    AutorizacaoService.ExigirAdministrador(sessao);
                    using var cadastro = new FormUsuarios(sessao, autenticacao);
                    cadastro.ShowDialog();
                    return;
                }

                using Form janela = sessao.Perfil == PerfilUsuario.Administrador
                    ? new FormMenuAdmin(sessao, produtoService, autenticacao, vendaService)
                    : new FormCaixa(sessao, vendaService);
                janela.ShowDialog();
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"Falha ao iniciar: {ex.GetType().Name}");
            string mensagem = ex is InvalidOperationException or UnauthorizedAccessException
                ? ex.Message
                : "Confira a configuração do MarketFlow.";
            MessageBox.Show(mensagem, "MarketFlow", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
