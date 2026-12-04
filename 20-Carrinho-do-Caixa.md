# Aula 20 — Carrinho do Operador de Caixa em Memória (`AsReadOnly`, `checked` e `Panel pnlEdicao`)

**Duração:** 3h30. **Pré-requisito:** [Aula 19](19-Reposicao-de-Estoque.md), produtos ativos com estoque positivo e uma conta `Caixa`. **Entrega:** classes encapsuladas `ItemCarrinho` e `Carrinho`, busca exata por código (`BuscarCodigoAsync`), versão inicial de `VendaService` e área de edição do `FormCaixa` montada dentro de `pnlEdicao` no Designer do Visual Studio 2022 (`A20.01`–`A20.06`).

| Bloco | Minutos | Atividade |
| --- | ---: | --- |
| Retomada | 15 | Entrar como `Caixa` e conferir produtos com estoque positivo no phpMyAdmin |
| Explicação | 30 | Coleção privada + `AsReadOnly()`, validação antes de substituir e `checked` (`OverflowException`) |
| Construção | 60 | Construir `ItemCarrinho`, `Carrinho`, `BuscarCodigoAsync` e `VendaService` inicial |
| Intervalo | 15 | Pausa |
| Prática | 60 | Montar `pnlEdicao` e `dgvCarrinho` no Designer do `FormCaixa` e rodar testes |
| Entrega | 30 | Comprovar agrupamento (`R$ 60,30`), remoção, descarte e estoque intacto no banco |

---

## 1. Regras de POO e Memória do Carrinho (`A20.01`–`A20.04`)

1. **Lista privada + `AsReadOnly()` (`A20.02`):** em `Carrinho`, declaramos `private readonly List<ItemCarrinho> _itens = new();` e expomos apenas `public IReadOnlyList<ItemCarrinho> Itens { get; }` apontando para `_itens.AsReadOnly()`. Nenhuma tela consegue fazer `carrinho.Itens.Add(...)` ou `.Clear()` sem passar pelos métodos validados de `Carrinho`!
2. **Validação antes de alterar o estado (`A20.03`):** quando o caixa bipar o mesmo produto novamente, criamos primeiro o candidato `new ItemCarrinho(produto, checked(...))` — se a quantidade acumulada ultrapassar `produto.Estoque`, a exceção é lançada **antes** de substituir `_itens[indice]`, preservando intacto o item anterior!
3. **Proteção contra estouro de inteiro (`checked`) (`A20.04`):** sem `checked`, `int.MaxValue + 1` viraria `-2.147.483.648` silenciosamente! Experimente em um console isolado:
   ```csharp
   try
   {
       int limite = int.MaxValue;
       int incremento = 1;
       int resultado = checked(limite + incremento);
   }
   catch (OverflowException)
   {
       Console.WriteLine("Estouro de inteiro interceptado com segurança pelo checked!");
   }
   ```
4. **Regra arquitetural (`A20.06`):** o carrinho vive 100% na memória RAM e **não baixa nem reserva estoque no MySQL**. A baixa definitiva com bloqueio `FOR UPDATE` entra na Aula 21.

---

## 2. Código Completo e Compilável desta Etapa (Camadas de Domínio, Dados e Serviço)

### Arquivo 1: `Models/ItemCarrinho.cs`
```csharp
namespace MarketFlowApp.Models;

public sealed class ItemCarrinho
{
    public ItemCarrinho(Produto produto, int quantidade)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(produto.Id);
        produto.GarantirDisponibilidade(quantidade);
        ProdutoId = produto.Id;
        Codigo = produto.Codigo;
        Nome = produto.Nome;
        Preco = produto.Preco;
        Quantidade = quantidade;
    }

    public int ProdutoId { get; private set; }
    public string Codigo { get; private set; }
    public string Nome { get; private set; }
    public decimal Preco { get; private set; }
    public int Quantidade { get; private set; }
    public decimal Subtotal => Preco * Quantidade;
}
```

### Arquivo 2: `Models/Carrinho.cs`
```csharp
namespace MarketFlowApp.Models;

public sealed class Carrinho
{
    private readonly List<ItemCarrinho> _itens = new();

    public Carrinho() => Itens = _itens.AsReadOnly();

    public IReadOnlyList<ItemCarrinho> Itens { get; }
    public decimal Total => _itens.Sum(item => item.Subtotal);

    public void Adicionar(Produto produto, int quantidade)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantidade);
        int indice = _itens.FindIndex(item => item.ProdutoId == produto.Id);
        if (indice < 0)
            _itens.Add(new ItemCarrinho(produto, quantidade));
        else
            _itens[indice] = new ItemCarrinho(produto, checked(_itens[indice].Quantidade + quantidade));
    }

    public void Remover(int produtoId) => _itens.RemoveAll(item => item.ProdutoId == produtoId);

    public void Limpar() => _itens.Clear();
}
```

### Passo 3 — Busca Exata por Código em `IProdutoRepository` e `ProdutoRepository` (`A20.05`)

Diferente da pesquisa do administrador (`LIKE`), o operador de caixa digita ou bipa o **código exato** (`WHERE codigo = @codigo`):

```csharp
// Em Repositories/IProdutoRepository.cs (adicione esta assinatura):
Task<Produto?> BuscarCodigoAsync(string codigo);
```

```csharp
// Em Repositories/ProdutoRepository.cs (adicione este método):
public async Task<Produto?> BuscarCodigoAsync(string codigo)
{
    await using var conexao = await _banco.OpenConnectionAsync();
    await using var cmd = conexao.CreateCommand();
    cmd.CommandText = """
        SELECT id, codigo, nome, preco, estoque, ativo FROM produto WHERE codigo = @codigo
        """;
    cmd.Parameters.AddWithValue("codigo", codigo);
    await using var leitor = await cmd.ExecuteReaderAsync();
    return await leitor.ReadAsync() ? Ler(leitor) : null;
}
```

### Arquivo 4: `Services/VendaService.cs` (Versão Inicial — `IVendaRepository` entra na Aula 21)
```csharp
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Repositories;

namespace MarketFlowApp.Services;

public sealed class VendaService
{
    private readonly IProdutoRepository _produtos;

    public VendaService(IProdutoRepository produtos) => _produtos = produtos;

    public Task<Produto?> BuscarProdutoAsync(SessaoUsuario sessao, string codigo)
    {
        AutorizacaoService.ExigirCaixa(sessao);
        codigo = codigo.Trim();
        if (codigo.Length is < 1 or > 30)
            throw new ArgumentException("Informe um código de 1 a 30 caracteres.");
        return _produtos.BuscarCodigoAsync(codigo);
    }
}
```

---

## 3. Montando a Área de Edição do `FormCaixa` no Designer (`Shift+F7`)

> [!IMPORTANT]
> **Por que colocar todos os controles de edição DENTRO de um `Panel` chamado `pnlEdicao`?**
> Na Aula 22, quando uma venda ficar em estado `Pendente` por queda de rede, bastará uma única linha (`pnlEdicao.Enabled = false;`) para travar de uma só vez a inclusão, remoção, descarte e pagamento, mantendo livres apenas `lblStatusOperacao` e `btnFinalizarVenda` fora do painel!

### Passo 1 — Criar `pnlEdicao` e Soltar os Controles Dentro Dele
Abra **`Views/FormCaixa.cs`** no Designer (`Shift+F7`). Arraste primeiro um **`Panel`** chamado **`pnlEdicao`** (`Location = 24; 18`, `Size = 802; 505`, `Anchor = Top, Bottom, Left, Right`) ocupando a parte superior da tela (acima de `lblStatusOperacao` e `btnSair`). Em seguida, arraste os controles abaixo **para dentro de `pnlEdicao`**:

| Controle | `(Name)` | Propriedades no `F4` | Evento (`⚡`) |
| --- | --- | --- | --- |
| `Label` | `lblCodigoProduto` | `Location = 0; 0`; `Size = 255; 26`; `AutoSize = False`; `Text = Código do produto`; `TabIndex = 0` | *(nenhum)* |
| `TextBox` | `txtCodigoProduto` | `Location = 0; 26`; `Size = 256; 28`; `MaxLength = 30`; `TabIndex = 1` | *(nenhum)* |
| `Label` | `lblQuantidade` | `Location = 276; 0`; `Size = 130; 26`; `AutoSize = False`; `Text = Quantidade`; `TabIndex = 2` | *(nenhum)* |
| `NumericUpDown` | `numQuantidade` | `Location = 276; 26`; `Size = 124; 28`; `Minimum = 1`; `Maximum = 2147483647`; `Value = 1`; `TabIndex = 3` | *(nenhum)* |
| `Button` | `btnAdicionar` | `Location = 416; 22`; `Size = 140; 34`; `Text = Adicionar`; `TabIndex = 4` (configure também `FormCaixa.AcceptButton = btnAdicionar`!) | `Click` → `btnAdicionar_Click` |
| `DataGridView` | `dgvCarrinho` | `Location = 0; 71`; `Size = 802; 245`; `ReadOnly = True`; `AllowUserToAddRows = False`; `AllowUserToDeleteRows = False`; `MultiSelect = False`; `RowHeadersVisible = False`; `SelectionMode = FullRowSelect`; `AutoSizeColumnsMode = Fill`; `Anchor = Top, Bottom, Left, Right`; `TabIndex = 5` | *(nenhum)* |
| `Button` | `btnRemoverItem` | `Location = 0; 329`; `Size = 152; 34`; `Text = Remover seleção`; `Anchor = Bottom, Left`; `TabIndex = 6` | `Click` → `btnRemoverItem_Click` |
| `Button` | `btnCancelarVenda` | `Location = 166; 329`; `Size = 158; 34`; `Text = Descartar carrinho`; `Anchor = Bottom, Left`; `TabIndex = 7` | `Click` → `btnCancelarVenda_Click` |
| `Label` | `lblTotal` | `Location = 432; 393`; `Size = 370; 30`; `AutoSize = False`; `Text = Total previsto: R$ 0,00`; `Font = Segoe UI, 12, Bold`; `Anchor = Bottom, Left`; `TabIndex = 12` | *(nenhum)* |

### Passo 2 — Configurar as 5 Colunas de `dgvCarrinho` (`▶` → Editar Colunas...)

| `(Name)` | Tipo da Coluna | `HeaderText` | `DataPropertyName` | `DefaultCellStyle.Format` |
| --- | --- | --- | --- | --- |
| `colCodigo` | `DataGridViewTextBoxColumn` | `Código` | `Codigo` | *(padrão)* |
| `colNome` | `DataGridViewTextBoxColumn` | `Produto` | `Nome` | *(padrão)* |
| `colPreco` | `DataGridViewTextBoxColumn` | `Preço` | `Preco` | **`C2`** |
| `colQuantidade` | `DataGridViewTextBoxColumn` | `Quantidade` | `Quantidade` | *(padrão)* |
| `colSubtotal` | `DataGridViewTextBoxColumn` | `Subtotal` | `Subtotal` | **`C2`** |

### Arquivo 5: `Views/FormCaixa.cs` (Etapa de Carrinho — Aula 20)
```csharp
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;
using MarketFlowApp.Views.Helpers;

namespace MarketFlowApp.Views;

public partial class FormCaixa : FormBase
{
    private readonly SessaoUsuario _sessao = null!;
    private readonly VendaService _vendas = null!;
    private readonly Carrinho _carrinho = new();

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
        AtualizarCarrinho();
    }

    private void AtualizarCarrinho()
    {
        dgvCarrinho.DataSource = _carrinho.Itens.ToList();
        lblTotal.Text = $"Total previsto: {_carrinho.Total:C}";
    }

    private async void btnAdicionar_Click(object? sender, EventArgs e)
    {
        await ExecutorSeguroUi.ExecutarAsync(this, async () =>
        {
            var produto = await _vendas.BuscarProdutoAsync(_sessao, txtCodigoProduto.Text)
                ?? throw new ArgumentException("Produto não encontrado.");
            _carrinho.Adicionar(produto, (int)numQuantidade.Value);
            txtCodigoProduto.Clear();
            numQuantidade.Value = 1;
            AtualizarCarrinho();
        });
        txtCodigoProduto.Focus();
    }

    private void btnRemoverItem_Click(object? sender, EventArgs e)
    {
        if (dgvCarrinho.CurrentRow?.DataBoundItem is ItemCarrinho item)
            _carrinho.Remover(item.ProdutoId);
        AtualizarCarrinho();
    }

    private void btnCancelarVenda_Click(object? sender, EventArgs e)
    {
        if (_carrinho.Itens.Count > 0 && MessageBox.Show(this, "Descartar o carrinho?", "Caixa",
                MessageBoxButtons.YesNo) == DialogResult.Yes)
        {
            _carrinho.Limpar();
            AtualizarCarrinho();
        }
    }

    private void btnSair_Click(object? sender, EventArgs e) => Close();
}
```

Em **`Program.cs`**, logo abaixo de `var produtoService = new ProdutoService(produtos);`, instancie `var vendaService = new VendaService(produtos);` e passe `vendaService` para o ramo do operador de caixa:
```csharp
var vendaService = new VendaService(produtos);
// ... e dentro do while (true):
using Form janela = sessao.Perfil == PerfilUsuario.Administrador
    ? new FormMenuAdmin(sessao, produtoService)
    : new FormCaixa(sessao, vendaService);
```

---

## 4. Testes Obrigatórios e Verificação Executável (`A20.01`–`A20.06`)

1. **Na tela (`F5` como `Caixa`):** como administrador, cadastre Arroz (`000123`, `R$ 25,90`) e Feijão (`000456`, `R$ 8,50`) e reponha 10 unidades de cada. Se algum código existir, confira preço e saldo antes de testar. Troque de usuário, entre com a conta da Aula 15 e adicione Arroz `1`, depois Arroz `1` (agrupa em uma linha de quantidade `2`!), depois Feijão `1` → **Total `R$ 60,30`**. Remova Feijão (`R$ 51,80`), descarte (`R$ 0,00`) e confira no phpMyAdmin que o saldo no MySQL **não diminuiu**.
2. **Recusas (`A20.05`):** teste código inexistente, código parcial, produto inativo e quantidade acumulada acima do saldo — o carrinho anterior deve permanecer intacto!
3. **Verificação executável (`A20.01`):** em um console separado com `net8.0-windows` e uma referência ao projeto da Aula 20, substitua o `Program.cs` pelo bloco abaixo. Esse console fica fora de `src/MarketFlowApp`.

   ```csharp
   using MarketFlowApp.Models;

   var arroz = new Produto(1, "000123", "Arroz", 25.90m, 10, true);
   var feijao = new Produto(2, "000456", "Feijão", 8.50m, 10, true);
   var carrinho = new Carrinho();
   carrinho.Adicionar(arroz, 1);
   carrinho.Adicionar(arroz, 1);
   carrinho.Adicionar(feijao, 1);
   if (carrinho.Itens.Count != 2 || carrinho.Itens[0].Quantidade != 2 || carrinho.Total != 60.30m)
       throw new Exception("Falha no agrupamento ou total do carrinho!");
   ```

Registre todas as evidências da [Aula 20 no Caderno de Atividades](ATIVIDADES-POR-CONCEITO.md#aula-20) no [Caderno de Evidências](CADERNO-DE-EVIDENCIAS.md).

[Anterior: Aula 19 — Reposição de estoque](19-Reposicao-de-Estoque.md) · [Próxima: Aula 21 — Venda com transação e concorrência](21-Venda-com-Transacao.md) · [Índice](README.md)
