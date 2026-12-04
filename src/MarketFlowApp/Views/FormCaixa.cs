using System.Diagnostics;
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Models.Pagamentos;
using MarketFlowApp.Services;
using MarketFlowApp.Views.Helpers;

namespace MarketFlowApp.Views;

/// <summary>Coordena a edição do carrinho, a prévia de pagamento e a confirmação da venda.</summary>
public partial class FormCaixa : FormBase
{
    // Pendente indica que o caixa ainda precisa obter o resultado definitivo de uma tentativa.
    private enum EstadoCaixa { Editando, Processando, Pendente }

    private readonly SessaoUsuario _sessao = null!;
    private readonly VendaService _vendas = null!;
    private readonly Carrinho _carrinho = new();
    private Guid _operacao = Guid.NewGuid();
    private EstadoCaixa _estado;
    private IFormaPagamento? _formaPendente;
    private decimal _recebidoPendente;

    // InitializeComponent monta os controles e liga os eventos definidos na outra parte da classe, em FormCaixa.Designer.cs.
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
        // Cada opção do seletor é um objeto que valida o pagamento e calcula o troco.
        cmbFormaPagamento.DisplayMember = nameof(IFormaPagamento.NomeExibicao);
        cmbFormaPagamento.DataSource = new IFormaPagamento[] { new PagamentoDinheiro(), new PagamentoPixSimulado() };
        AtualizarCarrinho();
    }

    private void AlterarEstado(EstadoCaixa estado, string mensagem)
    {
        // O estado controla quais ações ficam disponíveis durante o processamento e a retomada.
        _estado = estado;
        pnlEdicao.Enabled = estado == EstadoCaixa.Editando;
        btnFinalizarVenda.Enabled = estado != EstadoCaixa.Processando && _carrinho.Itens.Count > 0;
        btnFinalizarVenda.Text = estado == EstadoCaixa.Pendente ? "Retomar tentativa" : "Finalizar venda";
        btnSair.Enabled = estado == EstadoCaixa.Editando;
        lblStatusOperacao.Text = mensagem;
    }

    private void AtualizarCarrinho()
    {
        // Atualiza a grade e os valores previstos a partir do carrinho em memória.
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

    // Este manipulador é chamado pelo clique. O await aguarda a busca sem bloquear a thread da interface.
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

    // Limpa os dados da compra e gera o identificador que será usado pela próxima venda.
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
        // Uma recusa de negócio devolve o carrinho para edição com a mensagem de validação.
        catch (RegraVendaException ex)
        {
            AlterarEstado(EstadoCaixa.Editando, "Revise os dados da venda.");
            ExecutorSeguroUi.MostrarErro(this, ex);
            return;
        }
        // Sem confirmação do resultado, preserva a tentativa para que o operador possa retomá-la.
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

    // Impede o fechamento normal enquanto o resultado da venda ainda precisa ser confirmado.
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
