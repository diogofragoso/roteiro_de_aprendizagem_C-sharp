using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;

namespace MarketFlowApp.Views;

/// <summary>Abre as telas administrativas usando a sessão e os serviços já criados.</summary>
public partial class FormMenuAdmin : FormBase
{
    private readonly SessaoUsuario _sessao = null!;
    private readonly ProdutoService _produtos = null!;
    private readonly AutenticacaoService _autenticacao = null!;
    private readonly VendaService _vendas = null!;

    public FormMenuAdmin() => InitializeComponent();

    public FormMenuAdmin(SessaoUsuario sessao, ProdutoService produtos, AutenticacaoService autenticacao, VendaService vendas) : this()
    {
        AutorizacaoService.ExigirAdministrador(sessao);
        _sessao = sessao;
        _produtos = produtos;
        _autenticacao = autenticacao;
        _vendas = vendas;
        lblBoasVindas.Text = $"Olá, {sessao.Username}";
    }

    // As telas filhas são modais. O menu volta a receber interação quando a janela filha fecha.
    private void btnProdutos_Click(object? sender, EventArgs e)
    {
        using var janela = new FormProdutos(_sessao, _produtos);
        janela.ShowDialog(this);
    }

    private void btnUsuarios_Click(object? sender, EventArgs e)
    {
        using var janela = new FormUsuarios(_sessao, _autenticacao);
        janela.ShowDialog(this);
    }

    private void btnRelatorio_Click(object? sender, EventArgs e)
    {
        using var janela = new FormRelatorioVendas(_sessao, _vendas);
        janela.ShowDialog(this);
    }

    private void btnSair_Click(object? sender, EventArgs e) => Close();
}
