# Aula 22 — Finalização no Caixa: Polimorfismo (`IFormaPagamento`), Máquina de Estados e `FormClosing`

**Duração:** 3h30. **Pré-requisito:** [Aula 21](21-Venda-com-Transacao.md). **Entrega:** `FormCaixa` definitivo construído no **Designer do Visual Studio 2022** com seleção polimórfica de forma de pagamento (**Dinheiro** e **PIX simulado**), cálculo dinâmico de troco, comprovante didático (*sem valor fiscal*), proteção `FormClosing` e máquina de estados (`Editando`, `Processando`, `Pendente`) com reconciliação por `Guid` (`A22.01`–`A22.06`).

| Bloco | Minutos | Atividade |
| --- | ---: | --- |
| Retomada | 15 | Revisar `IFormaPagamento` e `VendaRepository.FinalizarVendaAsync` da Aula 21 |
| Explicação | 30 | Polimorfismo no `ComboBox`, erro conhecido (`RegraVendaException`) vs incerto e estados |
| Construção | 60 | Completar os controles de pagamento e finalização em `FormCaixa` no Designer |
| Intervalo | 15 | Pausa |
| Prática | 60 | Implementar `FormCaixa.cs` completo, testar Dinheiro/PIX, MySQL parado e resposta perdida |
| Entrega | 30 | Demonstrar todos os estados (`A22.01`–`A22.06`), `FormClosing` e recibo didático |

---

## 1. Polimorfismo na UI + Máquina de Estados do PDV (`A22.01` e `A22.02`)

### 1.1 Polimorfismo Real Sem `if/else` na Tela!
Preenchemos `cmbFormaPagamento` com duas instâncias que implementam **`IFormaPagamento`**:
```csharp
cmbFormaPagamento.DisplayMember = nameof(IFormaPagamento.NomeExibicao);
cmbFormaPagamento.DataSource = new IFormaPagamento[] { new PagamentoDinheiro(), new PagamentoPixSimulado() };
```
Quando o caixa escolhe **Dinheiro** ou **PIX simulado**, a janela **não precisa de `if (forma == "Dinheiro")`**: ela apenas chama `forma.CalcularTroco(_carrinho.Total, numValorRecebido.Value)` e entrega `forma` ao `VendaService`!

### 1.2 Máquina de Estados: Erro Antes do Commit vs Resultado Incerto Pós-Commit

```mermaid
stateDiagram-v2
    Editando --> Processando : clicar em Finalizar venda
    Processando --> Editando : confirmada ou RegraVendaException
    Processando --> Pendente : falha incerta de rede ou MySQL
    Pendente --> Processando : clicar em Retomar tentativa (mesmo Guid)
```

| Estado (`EstadoCaixa`) | `pnlEdicao` | `btnFinalizarVenda` | `btnSair` / Fechar `X` |
| --- | :---: | :---: | :---: |
| **`Editando`** | Habilitado | Habilitado (se carrinho > 0) — `"Finalizar venda"` | Permitido (confirma se carrinho > 0) |
| **`Processando`** | Bloqueado | Desabilitado | **Bloqueado (`e.Cancel = true`)** |
| **`Pendente`** | **Bloqueado** | Habilitado — **`"Retomar tentativa"`** | **Bloqueado (`e.Cancel = true`)** |

> [!WARNING]
> **Limite honesto (`A22.05`):** a tentativa pendente sobrevive na RAM enquanto `FormCaixa` estiver aberto. Em caso de falta de energia ou encerramento forçado do processo, consulte o `Guid` exibido em `lblStatusOperacao` diretamente no banco (`SELECT id, total, recebido FROM venda WHERE operacao = 'GUID_EXIBIDO';`) antes de refazer a compra.

---

## 2. Completando `Views/FormCaixa` no Designer do Visual Studio 2022 (`Shift+F7`)

Abra **`Views/FormCaixa.cs`** no Designer (`Shift+F7`) e adicione os controles finais respeitando **rigorosamente** quais ficam **dentro** e quais ficam **fora** de `pnlEdicao`:

### Controles Adicionados DENTRO de `pnlEdicao` (abaixo de `btnRemoverItem` / `btnCancelarVenda`)
| Controle | `(Name)` | Propriedades no `F4` | Evento (`⚡`) |
| --- | --- | --- | --- |
| `Label` | `lblFormaPagamento` | `Location = 0; 384`; `Size = 180; 26`; `AutoSize = False`; `Text = Forma de pagamento`; `Anchor = Bottom, Left`; `TabIndex = 8` | *(nenhum)* |
| `ComboBox` | `cmbFormaPagamento` | `Location = 0; 412`; `Size = 222; 29`; `DropDownStyle = DropDownList`; `Anchor = Bottom, Left`; `TabIndex = 9` | `SelectedIndexChanged` → `Pagamento_Alterado` |
| `Label` | `lblValorRecebido` | `Location = 238; 384`; `Size = 177; 26`; `AutoSize = False`; `Text = Valor recebido (R$)`; `Anchor = Bottom, Left`; `TabIndex = 10` | *(nenhum)* |
| `NumericUpDown` | `numValorRecebido` | `Location = 238; 412`; `Size = 172; 28`; `DecimalPlaces = 2`; `Maximum = 9999999999,99`; `ThousandsSeparator = True`; `Value = 0`; `Anchor = Bottom, Left`; `TabIndex = 11` | `ValueChanged` → `Pagamento_Alterado` |
| `Label` | `lblTrocoPrevisto` | `Location = 432; 431`; `Size = 370; 26`; `AutoSize = False`; `Text = Troco previsto: —`; `Anchor = Bottom, Left`; `TabIndex = 13` (abaixo de `lblTotal`) | *(nenhum)* |

### Controles FORA de `pnlEdicao` (na barra inferior do `FormCaixa`, ao lado de `btnSair`)
| Controle | `(Name)` | Propriedades no `F4` | Evento (`⚡`) |
| --- | --- | --- | --- |
| `Button` | `btnFinalizarVenda` | `Location = 24; 580`; `Size = 195; 34`; `Text = Finalizar venda`; `Enabled = False`; `Anchor = Bottom, Left`; `TabIndex = 2` | `Click` → `btnFinalizarVenda_Click` |
| `FormCaixa` | *(o próprio Form)* | Clique na barra de título / área livre → aba `⚡` | `FormClosing` → `FormCaixa_FormClosing` |

Confirme que `lblStatusOperacao` e `btnSair` continuam fora de `pnlEdicao`. Use `Anchor = Bottom, Left, Right` em `lblStatusOperacao` para a mensagem acompanhar a largura da janela, e `Bottom, Left` em `btnSair`.

---

## 3. Código Completo e Definitivo de `Views/FormCaixa.cs`

```csharp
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
```

---

## 4. Roteiro de Testes Obrigatórios (`A22.01`–`A22.06`)

1. **Dinheiro com troco (`A22.02` e `A22.06`):** monte carrinho de `R$ 60,30`, selecione **Dinheiro**, digite `100,00` → troco previsto `R$ 39,70`, finaliza exibindo comprovante didático sem valor fiscal e limpa o carrinho gerando novo `Guid`.
2. **PIX simulado (`A22.02`):** selecione **PIX simulado** → valor diferente do total é recusado (`RegraVendaException`, volta para `Editando`); valor exato confirma com troco `R$ 0,00`.
3. **Reconexão com MySQL parado (`A22.03` e `A22.05`):** com carrinho montado, pare o MySQL no XAMPP e clique em **Finalizar venda** → tela entra em **`Pendente`** (`pnlEdicao` travado, botão vira **`Retomar tentativa`**, tentar fechar no `X` é bloqueado por `FormClosing`!). Religue o MySQL no XAMPP e clique em **Retomar tentativa** → venda conclui normalmente!
4. **Simulação de resposta perdida após commit (`A22.04`):** em cópia temporária, adicione `private bool _simularRespostaPerdida = true;` a `FormCaixa`. Dentro do `try` de `btnFinalizarVenda_Click`, imediatamente após a atribuição de `confirmada` pelo serviço, inclua:

   ```csharp
   if (_simularRespostaPerdida)
   {
       _simularRespostaPerdida = false;
       throw new IOException("Resposta perdida na simulação.");
   }
   ```

   Confirme uma venda e anote a operação exibida. Antes de retomar, consulte `SELECT id, total FROM venda WHERE operacao = 'GUID_EXIBIDO';`. Clique em **Retomar tentativa** e confira que o comprovante mostra o mesmo ID e que houve uma única baixa. Remova o campo e o bloco de simulação ao concluir.

Registre todas as evidências da [Aula 22 no Caderno de Atividades](ATIVIDADES-POR-CONCEITO.md#aula-22) no [Caderno de Evidências](CADERNO-DE-EVIDENCIAS.md).

[Anterior: Aula 21 — Venda com transação](21-Venda-com-Transacao.md) · [Próxima: Aula 23 — Relatório de vendas](23-Relatorio-de-Vendas.md) · [Índice](README.md)
