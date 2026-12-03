using System.Diagnostics;
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Models.Pagamentos;
using MarketFlowApp.Services;
using MarketFlowApp.Views.Helpers;

namespace MarketFlowApp.Views;

public partial class FormCaixa : FormBase
{
    private enum EstadoCaixa { Editando, Processando, Pendente }

    private readonly SessaoUsuario _sessao = null!;
    private readonly VendaService _vendas = null!;
    private readonly Carrinho _carrinho = new();
    private Guid _operacao = Guid.NewGuid();
    private EstadoCaixa _estado;
    private IFormaPagamento? _formaPendente;
    private decimal _recebidoPendente;

    public FormCaixa()
    {
        InitializeComponent();
        dgvCarrinho.AutoGenerateColumns = false;
    }

    public FormCaixa(SessaoUsuario sessao, VendaService vendas) : this()
    {
        AutorizacaoService.ExigirCaixa(sessao);
        _sessao = sessao;
        _vendas = vendas;
        Text = $"MarketFlow | Caixa de {sessao.Username}";
        cmbFormaPagamento.DisplayMember = nameof(IFormaPagamento.NomeExibicao);
        cmbFormaPagamento.DataSource = new IFormaPagamento[] { new PagamentoDinheiro(), new PagamentoPixSimulado() };
        AtualizarCarrinho();
    }

    private void AlterarEstado(EstadoCaixa estado, string mensagem)
    {
        _estado = estado;
        pnlEdicao.Enabled = estado == EstadoCaixa.Editando;
        btnFinalizarVenda.Enabled = estado != EstadoCaixa.Processando && _carrinho.Itens.Count > 0;
        btnFinalizarVenda.Text = estado == EstadoCaixa.Pendente ? "Retomar tentativa" : "Finalizar venda";
        btnSair.Enabled = estado == EstadoCaixa.Editando;
        lblStatusOperacao.Text = mensagem;
    }

    private void AtualizarCarrinho()
    {
        dgvCarrinho.DataSource = _carrinho.Itens.ToList();
        lblTotal.Text = $"Total previsto: {_carrinho.Total:C}";
        AtualizarTroco();
        if (_estado == EstadoCaixa.Editando)
            btnFinalizarVenda.Enabled = _carrinho.Itens.Count > 0;
    }

    private void AtualizarTroco()
    {
        lblTrocoPrevisto.Text = "Troco previsto: —";
        if (_carrinho.Itens.Count == 0 || cmbFormaPagamento.SelectedItem is not IFormaPagamento forma)
            return;
        try
        {
            lblTrocoPrevisto.Text = $"Troco previsto: {forma.CalcularTroco(_carrinho.Total, numValorRecebido.Value):C}";
        }
        catch (ArgumentException)
        {
            // O valor ainda está sendo digitado. A finalização fornece a mensagem de validação.
        }
    }

    private async void btnAdicionar_Click(object? sender, EventArgs e)
    {
        AlterarEstado(EstadoCaixa.Processando, "Buscando produto…");
        await ExecutorSeguroUi.ExecutarAsync(this, async () =>
        {
            var produto = await _vendas.BuscarProdutoAsync(_sessao, txtCodigoProduto.Text)
                ?? throw new ArgumentException("Produto não encontrado.");
            _carrinho.Adicionar(produto, (int)numQuantidade.Value);
            txtCodigoProduto.Clear();
            numQuantidade.Value = 1;
            AtualizarCarrinho();
        });
        AlterarEstado(EstadoCaixa.Editando, "Edite o carrinho ou finalize a venda.");
        txtCodigoProduto.Focus();
    }

    private void btnRemoverItem_Click(object? sender, EventArgs e)
    {
        if (dgvCarrinho.CurrentRow?.DataBoundItem is ItemCarrinho item)
            _carrinho.Remover(item.ProdutoId);
        AtualizarCarrinho();
    }

    private void LimparVenda()
    {
        _carrinho.Limpar();
        _operacao = Guid.NewGuid();
        _formaPendente = null;
        numValorRecebido.Value = 0;
        txtCodigoProduto.Clear();
        numQuantidade.Value = 1;
        AtualizarCarrinho();
    }

    private void btnCancelarVenda_Click(object? sender, EventArgs e)
    {
        if (_carrinho.Itens.Count > 0 && MessageBox.Show(this, "Descartar o carrinho?", "Caixa",
                MessageBoxButtons.YesNo) == DialogResult.Yes)
        {
            LimparVenda();
            AlterarEstado(EstadoCaixa.Editando, "Carrinho descartado.");
        }
    }

    private void Pagamento_Alterado(object? sender, EventArgs e) => AtualizarTroco();

    private async void btnFinalizarVenda_Click(object? sender, EventArgs e)
    {
        if (_estado == EstadoCaixa.Processando || _carrinho.Itens.Count == 0)
            return;

        if (_estado == EstadoCaixa.Editando)
        {
            if (cmbFormaPagamento.SelectedItem is not IFormaPagamento forma)
                return;
            _formaPendente = forma;
            _recebidoPendente = numValorRecebido.Value;
        }

        AlterarEstado(EstadoCaixa.Processando, "Confirmando a venda…");
        VendaConfirmadaDto confirmada;
        try
        {
            // A tentativa usa os mesmos itens, pagamento e Guid até haver resposta definitiva.
            confirmada = await _vendas.FinalizarVendaAsync(_sessao, _operacao, _carrinho.Itens,
                _formaPendente!, _recebidoPendente);
        }
        catch (RegraVendaException ex)
        {
            AlterarEstado(EstadoCaixa.Editando, "Revise os dados da venda.");
            ExecutorSeguroUi.MostrarErro(this, ex);
            return;
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"Falha ao confirmar venda: {ex.GetType().Name}");
            AlterarEstado(EstadoCaixa.Pendente, $"Resultado incerto. Confira o MySQL e retome a operação {_operacao:D}.");
            return;
        }

        LimparVenda();
        AlterarEstado(EstadoCaixa.Editando, $"Venda {confirmada.Id} confirmada.");
        MessageBox.Show(this, $"Venda {confirmada.Id}\nTotal: {confirmada.Total:C}\nRecebido: {confirmada.Recebido:C}\nTroco: {confirmada.Troco:C}",
            "Comprovante didático, sem valor fiscal");
        txtCodigoProduto.Focus();
    }

    private void FormCaixa_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_estado != EstadoCaixa.Editando)
        {
            e.Cancel = true;
            MessageBox.Show(this, "Conclua a operação em andamento antes de sair.");
        }
        else if (_carrinho.Itens.Count > 0 && MessageBox.Show(this, "Descartar o carrinho e sair?", "Caixa",
                     MessageBoxButtons.YesNo) != DialogResult.Yes)
        {
            e.Cancel = true;
        }
    }

    private void btnSair_Click(object? sender, EventArgs e) => Close();
}
