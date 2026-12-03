# Aula 18 — CRUD Completo de Produtos (Create, Update e Delete Lógico) e Concorrência `1062`

**Duração:** 3h30. **Pré-requisito:** [Aula 17](17-Consulta-de-Produtos.md). **Entrega:** `FormProdutos` completando **C**reate, **R**ead, **U**pdate (por `DataBoundItem`) e **D**elete lógico (`ativo = 0`) com confirmação `YesNo`, tratamento do erro `1062` (código duplicado no MySQL) e preservação dos campos digitados quando ocorre erro (`A18.01`–`A18.06`).

| Bloco | Minutos | Atividade |
| --- | ---: | --- |
| Retomada | 15 | Consultar os produtos existentes na `dgvProdutos` da Aula 17 |
| Explicação | 30 | `INSERT` vs `UPDATE`, `DataBoundItem`, `UseAffectedRows = false`, erro `1062` e exclusão lógica |
| Construção | 60 | Implementar `InativarAsync` no repositório/serviço e arrastar os controles CRUD no Designer |
| Intervalo | 15 | Pausa |
| Prática | 60 | Programar Novo, Editar, Salvar e Inativar com confirmação e preservação de campos |
| Entrega | 30 | Demonstrar todos os cenários (`A18.01`–`A18.06`) e conferir no phpMyAdmin |

---

## 1. As 5 Decisões Profissionais de um CRUD Real

1. **Um único formulário para Incluir e Editar (`private int _idEdicao;`):**
   - `_idEdicao == 0` → `produto.EhNovo` é `true` → executa **`INSERT`** (`estoque = 0`, `ativo = 1`).
   - `_idEdicao > 0` → `produto.EhNovo` é `false` → executa **`UPDATE ... WHERE id = @id AND ativo = 1`** mantendo ID e saldo intactos.
   - O botão **Novo** zera `_idEdicao = 0;` e muda `lblEdicao.Text = "Novo produto";` para impedir sobrescrever o produto anterior!
2. **Seleção segura via `DataBoundItem` (`A18.02`):** `dgvProdutos.CurrentRow?.DataBoundItem as Produto` devolve diretamente a instância `Produto` da linha selecionada (sem depender de índices frágeis de coluna!).
3. **Por que `UseAffectedRows = false` na conexão (Aula 13)? (`A18.03`)**
   No MySQL, ao salvar um produto editado **sem alterar nenhum texto**, `affected_rows` padrão devolveria `0`, confundindo com "produto inexistente". Com `UseAffectedRows = false`, o MySQL devolve o número de **linhas encontradas (`matched rows`)**: `1` se o produto ativo existe, `0` se foi inativado por outra janela!
4. **Concorrência de código duplicado — Erro MySQL `1062` (`A18.04`):**
   Fazer um `SELECT` antes do `INSERT` **não** impede dois administradores clicando ao mesmo tempo. Quem decide atomicamente é a restrição `UNIQUE` no MySQL, lançando `MySqlException` com **`Number == 1062`**, já traduzida pelo nosso `ExecutorSeguroUi.cs`!
5. **Exclusão lógica (`ativo = 0`) vs `DELETE` (`A18.05`):** preserva a integridade das vendas históricas e mantém o código reservado.

---

## 2. Evoluindo Contrato, Repositório e Serviço (`A18.05`)

### Em `Repositories/IProdutoRepository.cs` (acrescente o método):
```csharp
Task InativarAsync(int id);
```

### Em `Repositories/ProdutoRepository.cs` (acrescente o método):
```csharp
public async Task InativarAsync(int id)
{
    await using var conexao = await _banco.OpenConnectionAsync();
    await using var cmd = conexao.CreateCommand();
    cmd.CommandText = "UPDATE produto SET ativo = 0 WHERE id = @id AND ativo = 1";
    cmd.Parameters.AddWithValue("id", id);
    if (await cmd.ExecuteNonQueryAsync() != 1)
        throw new InvalidOperationException("Produto inexistente ou já inativo.");
}
```

### Em `Services/ProdutoService.cs` (acrescente o método):
```csharp
public Task InativarAsync(SessaoUsuario sessao, int id)
{
    AutorizacaoService.ExigirAdministrador(sessao);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
    return _produtos.InativarAsync(id);
}
```

---

## 3. Adicionando a Área CRUD em `Views/FormProdutos` pelo Designer (`Shift+F7`)

Abra **`Views/FormProdutos.cs`** no Designer (`Shift+F7`) e adicione **todos os 11 controles** abaixo da `dgvProdutos` (deixando espaço na parte inferior para o bloco de reposição da Aula 19):

| Controle | `(Name)` | Propriedades no `F4` | Evento (`⚡`) |
| --- | --- | --- | --- |
| `Label` | `lblEdicao` | `Location = 24; 369`; `Size = 798; 26`; `AutoSize = False`; `Text = Novo produto`; `Font = Segoe UI, 11, Bold`; `Anchor = Bottom, Left`; `TabIndex = 4` | *(nenhum)* |
| `Label` | `lblCodigo` | `Location = 24; 406`; `Size = 140; 26`; `AutoSize = False`; `Text = Código`; `Anchor = Bottom, Left`; `TabIndex = 5` | *(nenhum)* |
| `TextBox` | `txtCodigo` | `Location = 24; 430`; `Size = 153; 28`; `MaxLength = 30`; `Anchor = Bottom, Left`; `TabIndex = 6` | *(nenhum)* |
| `Label` | `lblNome` | `Location = 192; 406`; `Size = 140; 26`; `AutoSize = False`; `Text = Nome`; `Anchor = Bottom, Left`; `TabIndex = 7` | *(nenhum)* |
| `TextBox` | `txtNome` | `Location = 192; 430`; `Size = 337; 28`; `MaxLength = 120`; `Anchor = Bottom, Left`; `TabIndex = 8` | *(nenhum)* |
| `Label` | `lblPreco` | `Location = 544; 406`; `Size = 140; 26`; `AutoSize = False`; `Text = Preço (R$)`; `Anchor = Bottom, Left`; `TabIndex = 9` | *(nenhum)* |
| `NumericUpDown` | `numPreco` | `Location = 544; 430`; `Size = 130; 28`; `DecimalPlaces = 2`; `Maximum = 99999999,99`; `ThousandsSeparator = True`; `Value = 0`; `Anchor = Bottom, Left`; `TabIndex = 10` | *(nenhum)* |
| `Button` | `btnNovo` | `Location = 24; 474`; `Size = 125; 34`; `Text = Novo`; `Anchor = Bottom, Left`; `TabIndex = 11` | `Click` → `btnNovo_Click` |
| `Button` | `btnEditar` | `Location = 161; 474`; `Size = 125; 34`; `Text = Editar seleção`; `Anchor = Bottom, Left`; `TabIndex = 12` | `Click` → `btnEditar_Click` |
| `Button` | `btnSalvar` | `Location = 298; 474`; `Size = 125; 34`; `Text = Salvar`; `Anchor = Bottom, Left`; `TabIndex = 13` | `Click` → `btnSalvar_Click` |
| `Button` | `btnInativar` | `Location = 435; 474`; `Size = 142; 34`; `Text = Inativar seleção`; `Anchor = Bottom, Left`; `TabIndex = 14` | `Click` → `btnInativar_Click` |

---

## 4. Código Completo de `Views/FormProdutos.cs` (Etapa CRUD — Aula 18)

```csharp
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;
using MarketFlowApp.Views.Helpers;

namespace MarketFlowApp.Views;

public partial class FormProdutos : FormBase
{
    private readonly SessaoUsuario _sessao = null!;
    private readonly ProdutoService _produtos = null!;
    private int _idEdicao;

    private Produto? Selecionado => dgvProdutos.CurrentRow?.DataBoundItem as Produto;

    public FormProdutos()
    {
        InitializeComponent();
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
}
```

---

## 5. Roteiro de Testes Obrigatórios e Erros Comuns (`A18.01`–`A18.06`)

Execute com **`F5`** como Administrador e registre os resultados:
1. **Inclusão (`A18.01`):** cadastre `000123` / `Arroz 5 kg` / `25,90` → aparece na grade com `Estoque = 0` e `Ativo` marcado.
2. **Edição e sem alteração (`A18.02`–`A18.03`):** selecione na grade, clique em **Editar seleção**, salve sem mudar nada (deve aceitar sem erro!) e depois altere o preço para `26,50`; clique em **Novo** e cadastre `000456` / `Feijão 1 kg` / `8,50` provando que não sobrescreveu o anterior.
3. **Duplicidade `1062` e preservação (`A18.04` e `A18.06`):** tente cadastrar novamente o código `000123` → exibe `"Já existe um cadastro com esse código ou nome de usuário."` e **mantém os campos preenchidos** para você corrigir!
4. **Inativação lógica (`A18.05`):** clique em **Inativar seleção**, escolha **Não** (preserva ativo); repita e escolha **Sim** (`Ativo` fica desmarcado). Feche e reabra `FormProdutos` comprovando persistência e que o código continua reservado no banco.

| Erro / Sintoma | Causa provável | Como resolver |
| --- | --- | --- |
| **`CS0103`: `lblEdicao` não existe** | Esqueceu de criar o `Label` `lblEdicao` no Designer. | Arraste o `Label` acima dos campos e configure `(Name) = lblEdicao` no `F4`. |
| **Salvar edição sem alterar nada acusa "Produto inexistente"** | Faltou `UseAffectedRows = false` em `ConfiguracaoBanco.cs`. | Confirme `UseAffectedRows = false` no `MySqlConnectionStringBuilder` (Aula 13). |

Registre todas as evidências da [Aula 18 no Caderno de Atividades](ATIVIDADES-POR-CONCEITO.md#aula-18) no [Caderno de Evidências](CADERNO-DE-EVIDENCIAS.md).

[Anterior: Aula 17 — Consulta de produtos](17-Consulta-de-Produtos.md) · [Próxima: Aula 19 — Reposição de estoque](19-Reposicao-de-Estoque.md) · [Índice](README.md)
