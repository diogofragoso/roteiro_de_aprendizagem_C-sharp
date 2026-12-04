using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;
using MarketFlowApp.Views.Helpers;

namespace MarketFlowApp.Views;

/// <summary>Mostra o catálogo e encaminha cadastro, edição, inativação e reposição ao serviço.</summary>
public partial class FormProdutos : FormBase
{
    private readonly SessaoUsuario _sessao = null!;
    private readonly ProdutoService _produtos = null!;
    // Zero indica cadastro. Um ID positivo identifica o produto selecionado para editar.
    private int _idEdicao;

    // Obtém o objeto Produto vinculado à linha atual da grade.
    private Produto? Selecionado => dgvProdutos.CurrentRow?.DataBoundItem as Produto;

    public FormProdutos()
    {
        InitializeComponent();
        // Usa as colunas definidas no Designer para controlar quais propriedades aparecem na grade.
        dgvProdutos.AutoGenerateColumns = false;
    }

    public FormProdutos(SessaoUsuario sessao, ProdutoService produtos) : this()
    {
        AutorizacaoService.ExigirAdministrador(sessao);
        _sessao = sessao;
        _produtos = produtos;
    }

    private async Task AtualizarListaAsync()
    {
        dgvProdutos.DataSource = (await _produtos.ListarAsync(_sessao, txtBusca.Text)).ToList();
    }

    private async void FormProdutos_Shown(object? sender, EventArgs e) =>
        await ExecutorSeguroUi.ExecutarAsync(this, AtualizarListaAsync);

    private async void btnBuscar_Click(object? sender, EventArgs e) =>
        await ExecutorSeguroUi.ExecutarAsync(this, AtualizarListaAsync);

    private void LimparEdicao()
    {
        _idEdicao = 0;
        lblEdicao.Text = "Novo produto";
        txtCodigo.Clear();
        txtNome.Clear();
        numPreco.Value = 0;
    }

    private void btnNovo_Click(object? sender, EventArgs e)
    {
        LimparEdicao();
        txtCodigo.Focus();
    }

    private void btnEditar_Click(object? sender, EventArgs e)
    {
        if (Selecionado is not { Ativo: true } produto)
        {
            MessageBox.Show(this, "Selecione um produto ativo.");
            return;
        }
        _idEdicao = produto.Id;
        lblEdicao.Text = $"Editar produto {produto.Codigo}";
        txtCodigo.Text = produto.Codigo;
        txtNome.Text = produto.Nome;
        numPreco.Value = produto.Preco;
        txtCodigo.Focus();
    }

    // A mesma ação serve para cadastro e edição. Depois de salvar, recarrega a lista do banco.
    private async void btnSalvar_Click(object? sender, EventArgs e) =>
        await ExecutorSeguroUi.ExecutarAsync(this, async () =>
        {
            await _produtos.SalvarAsync(_sessao, _idEdicao, txtCodigo.Text, txtNome.Text, numPreco.Value);
            LimparEdicao();
            await AtualizarListaAsync();
        });

    private async void btnInativar_Click(object? sender, EventArgs e)
    {
        if (Selecionado is not { Ativo: true } produto)
        {
            MessageBox.Show(this, "Selecione um produto ativo.");
            return;
        }
        if (MessageBox.Show(this, $"Inativar {produto.Nome}?", "Produtos", MessageBoxButtons.YesNo) != DialogResult.Yes)
            return;

        await ExecutorSeguroUi.ExecutarAsync(this, async () =>
        {
            await _produtos.InativarAsync(_sessao, produto.Id);
            if (_idEdicao == produto.Id)
                LimparEdicao();
            await AtualizarListaAsync();
        });
    }

    private async void btnRepor_Click(object? sender, EventArgs e)
    {
        if (Selecionado is not { Ativo: true } produto)
        {
            MessageBox.Show(this, "Selecione um produto ativo.");
            return;
        }
        await ExecutorSeguroUi.ExecutarAsync(this, async () =>
        {
            await _produtos.ReporEstoqueAsync(_sessao, produto.Id, (int)numQtdReposicao.Value);
            numQtdReposicao.Value = 1;
            await AtualizarListaAsync();
        });
    }
}
