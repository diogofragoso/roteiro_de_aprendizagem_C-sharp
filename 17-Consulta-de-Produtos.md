# Aula 17 — CRUD de Produtos (R — Read): Consulta Parametrizada no MySQL e `DataGridView` no Designer

**Duração:** 3h30. **Pré-requisito:** [Aula 16](16-Modelo-de-Produtos.md). **Entrega:** `ProdutoRepository` (`Ler`, `ListarAsync`, `SalvarAsync`), `ProdutoService.ListarAsync`, janela `FormProdutos` construída pelo **Designer do Visual Studio 2022** com busca parcial parametrizada (`LOWER`/`LIKE`/`ESCAPE '!'`/`LIMIT 200`) e grade `DataGridView` carregada assincronamente no evento `Shown` (`A17.01`–`A17.05`).

| Bloco | Minutos | Atividade |
| --- | ---: | --- |
| Retomada | 15 | Conferir tabelas `produto`/`movimento_estoque` e `Produto` da Aula 16 |
| Explicação | 30 | `LOWER(...) LIKE LOWER(...)`, `ESCAPE '!'`, `LIMIT 200`, `MySqlDataReader` e `DataGridView` |
| Construção | 60 | Implementar `ProdutoRepository`, `ProdutoService.ListarAsync` e dados de exemplo (`004`) |
| Intervalo | 15 | Pausa |
| Prática | 60 | Montar `FormProdutos` no Designer (colunas manuais + `Shown`) e ligar em `FormMenuAdmin` |
| Entrega | 30 | Testar busca parcial, vazia, `%`, `_`, apóstrofo, rede e autorização de caixa |

---

## 1. Conceitos do **Read (R)** no MySQL/MariaDB (`A17.01`–`A17.04`)

### 1.1 Busca Insensível a Maiúsculas com Collation Binária (`utf8mb4_bin`) e `ESCAPE '!'`
- Como criamos `marketflow_db` com `utf8mb4_bin`, uma busca simples `nome LIKE @busca` diferenciaria `"Café"` de `"café"`. Por isso usamos **`LOWER(nome) LIKE LOWER(@busca) ESCAPE '!'`**.
- **Por que `ESCAPE '!'`?** Se o operador pesquisar literalmente `"10%"` ou `"A_1"`, sem escape o MySQL interpretaria `%` e `_` como curingas! Escapando `!`, `%` e `_` antes de envolver com `%...%`, qualquer símbolo digitado é buscado literalmente e com 100% de proteção contra SQL Injection.
- **`ORDER BY nome, id LIMIT 200`:** ordenação estável e teto de 200 linhas para proteger memória e rede.

### 1.2 Mapa Posicional do `MySqlDataReader` (`A17.03`)

| Coluna no `SELECT` | Índice | Método no `MySqlDataReader` | Propriedade em `Produto` |
| --- | :---: | --- | --- |
| `id` | `0` | `leitor.GetInt32(0)` | `Id` (`int`) |
| `codigo` | `1` | `leitor.GetString(1)` | `Codigo` (`string`) |
| `nome` | `2` | `leitor.GetString(2)` | `Nome` (`string`) |
| `preco` | `3` | `leitor.GetDecimal(3)` | `Preco` (`decimal`) |
| `estoque` | `4` | `leitor.GetInt32(4)` | `Estoque` (`int`) |
| `ativo` | `5` | `leitor.GetBoolean(5)` | `Ativo` (`bool`) |

> [!WARNING]
> **Armadilha clássica do Windows Forms Designer (`AutoGenerateColumns`):**
> A propriedade `dgvProdutos.AutoGenerateColumns` pode não aparecer na janela Propriedades (`F4`) do Visual Studio 2022 quando a grade é configurada manualmente. Nesta construção, definimos **`dgvProdutos.AutoGenerateColumns = false;`** no **construtor de `FormProdutos.cs`** logo após `InitializeComponent()`, garantindo que a grade exiba apenas as 5 colunas configuradas por você!

---

## 2. Código Completo e Compilável desta Etapa (Camadas de Dados e Serviço)

### Massa Opcional de Teste (`004-seed-laboratorio-opcional.sql`)
Para testar buscas hoje (antes de criar o botão Salvar na Aula 18), você pode executar [database/004-seed-laboratorio-opcional.sql](database/004-seed-laboratorio-opcional.sql) no phpMyAdmin (primeiro teste com a tabela vazia para comprovar grade vazia sem erro!):

```sql
USE marketflow_db;

-- Os produtos começam com estoque zero. Reponha pelo menu administrativo.
-- Em nova execução, os códigos já cadastrados mantêm os dados existentes.
INSERT INTO produto (codigo, nome, preco)
VALUES ('A01', 'Arroz 1 kg', 6.90), ('B02', 'Feijão 1 kg', 8.50), ('C03', 'Café 500 g', 19.90)
ON DUPLICATE KEY UPDATE codigo = produto.codigo;
```

### Arquivo 1: `Repositories/IProdutoRepository.cs` (Acrescentando `ListarAsync`)
```csharp
using MarketFlowApp.Models;

namespace MarketFlowApp.Repositories;

public interface IProdutoRepository
{
    Task<IReadOnlyList<Produto>> ListarAsync(string busca);
    Task SalvarAsync(Produto produto);
}
```

### Arquivo 2: `Repositories/ProdutoRepository.cs` (`Shift+Alt+C` em `Repositories`)
```csharp
using MarketFlowApp.Models;
using MySqlConnector;

namespace MarketFlowApp.Repositories;

public sealed class ProdutoRepository : IProdutoRepository
{
    private readonly MySqlDataSource _banco;

    public ProdutoRepository(MySqlDataSource banco) => _banco = banco;

    internal static Produto Ler(MySqlDataReader leitor) => new(
        leitor.GetInt32(0),
        leitor.GetString(1),
        leitor.GetString(2),
        leitor.GetDecimal(3),
        leitor.GetInt32(4),
        leitor.GetBoolean(5));

    public async Task<IReadOnlyList<Produto>> ListarAsync(string busca)
    {
        await using var conexao = await _banco.OpenConnectionAsync();
        await using var cmd = conexao.CreateCommand();
        cmd.CommandText = """
            SELECT id, codigo, nome, preco, estoque, ativo FROM produto
            WHERE LOWER(nome) LIKE LOWER(@busca) ESCAPE '!'
               OR LOWER(codigo) LIKE LOWER(@busca) ESCAPE '!'
            ORDER BY nome, id LIMIT 200
            """;
        string termo = busca.Replace("!", "!!").Replace("%", "!%").Replace("_", "!_");
        cmd.Parameters.AddWithValue("busca", $"%{termo}%");

        var produtos = new List<Produto>();
        await using var leitor = await cmd.ExecuteReaderAsync();
        while (await leitor.ReadAsync())
            produtos.Add(Ler(leitor));
        return produtos;
    }

    public async Task SalvarAsync(Produto produto)
    {
        await using var conexao = await _banco.OpenConnectionAsync();
        await using var cmd = conexao.CreateCommand();
        cmd.CommandText = produto.EhNovo
            ? "INSERT INTO produto(codigo, nome, preco) VALUES (@codigo, @nome, @preco)"
            : "UPDATE produto SET codigo = @codigo, nome = @nome, preco = @preco WHERE id = @id AND ativo = 1";
        cmd.Parameters.AddWithValue("codigo", produto.Codigo);
        cmd.Parameters.AddWithValue("nome", produto.Nome);
        cmd.Parameters.AddWithValue("preco", produto.Preco);
        if (!produto.EhNovo)
            cmd.Parameters.AddWithValue("id", produto.Id);
        if (await cmd.ExecuteNonQueryAsync() != 1)
            throw new InvalidOperationException("Produto inexistente ou inativo. Atualize a lista.");
    }
}
```

### Arquivo 3: `Services/ProdutoService.cs` (Acrescentando `ListarAsync`)
```csharp
public Task<IReadOnlyList<Produto>> ListarAsync(SessaoUsuario sessao, string busca)
{
    AutorizacaoService.ExigirAdministrador(sessao);
    return _produtos.ListarAsync(busca.Trim());
}
```

---

## 3. Montando `Views/FormProdutos` no Designer do Visual Studio 2022 (`A17.04`–`A17.05`)

### Passo 1 — Criar o Formulário Herdando de `FormBase`
1. Clique direito em **`Views`** → **Adicionar → Formulário (Windows Forms)...** → nomeie **`FormProdutos.cs`**.
2. Em `FormProdutos.cs` (`F7`), troque `: Form` por **`: FormBase`** e compile (`Ctrl+Shift+B`).
3. No Designer (`Shift+F7`), selecione o formulário → `F4` → configure:
   - `Text` = `MarketFlow | Produtos e estoque`
   - `ClientSize` = `846; 570` | `MinimumSize` = `862; 609`
   - Evento `⚡ Shown` → **`FormProdutos_Shown`**

### Passo 2 — Arrastar os Controles da Área de Busca e Grade

| Controle | `(Name)` | Propriedades no `F4` | Evento (`⚡`) |
| --- | --- | --- | --- |
| `Label` | `lblBusca` | `Location = 24; 18`; `Size = 150; 26`; `AutoSize = False`; `Text = Nome ou código`; `TabIndex = 0` | *(nenhum)* |
| `TextBox` | `txtBusca` | `Location = 24; 44`; `Size = 640; 28`; `MaxLength = 120`; `Anchor = Top, Left, Right`; `TabIndex = 1` | *(nenhum)* |
| `Button` | `btnBuscar` | `Location = 688; 40`; `Size = 134; 34`; `Text = Buscar`; `Anchor = Top, Right`; `TabIndex = 2` | `Click` → `btnBuscar_Click` |
| `DataGridView` | `dgvProdutos` | `Location = 24; 88`; `Size = 798; 270`; `ReadOnly = True`; `AllowUserToAddRows = False`; `AllowUserToDeleteRows = False`; `MultiSelect = False`; `RowHeadersVisible = False`; `SelectionMode = FullRowSelect`; `AutoSizeColumnsMode = Fill`; `Anchor = Top, Bottom, Left, Right`; `TabIndex = 3` | *(nenhum)* |

### Passo 3 — Configurar as 5 Colunas de `dgvProdutos` no Editor Visual do VS 2022
Clique na setinha **`▶`** no canto superior direito da `dgvProdutos` → **Editar Colunas...** → clique em **Adicionar...** para cada linha abaixo:

| `(Name)` | Tipo da Coluna | `HeaderText` | `DataPropertyName` | `DefaultCellStyle.Format` |
| --- | --- | --- | --- | --- |
| `colCodigo` | `DataGridViewTextBoxColumn` | `Código` | `Codigo` | *(padrão)* |
| `colNome` | `DataGridViewTextBoxColumn` | `Nome` | `Nome` | *(padrão)* |
| `colPreco` | `DataGridViewTextBoxColumn` | `Preço` | `Preco` | **`C2`** |
| `colEstoque` | `DataGridViewTextBoxColumn` | `Estoque` | `Estoque` | *(padrão)* |
| `colAtivo` | **`DataGridViewCheckBoxColumn`** | `Ativo` | `Ativo` | *(padrão)* |

### Arquivo 4: `Views/FormProdutos.cs` (Etapa de Consulta — Aula 17)
```csharp
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;
using MarketFlowApp.Views.Helpers;

namespace MarketFlowApp.Views;

public partial class FormProdutos : FormBase
{
    private readonly SessaoUsuario _sessao = null!;
    private readonly ProdutoService _produtos = null!;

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
}
```

### Passo 4 — Conectar em `FormMenuAdmin.cs` e `Program.cs` (`A17.05`)
1. No Designer de `FormMenuAdmin.cs`, altere `btnProdutos.Enabled` para **`True`**.
2. Em **`Views/FormMenuAdmin.cs`**, mantenha `_sessao` e o construtor vazio. Acrescente `_produtos` e substitua o construtor que recebe `SessaoUsuario` e o evento `btnProdutos_Click` pelo bloco abaixo:
   ```csharp
   private readonly ProdutoService _produtos = null!;

   public FormMenuAdmin(SessaoUsuario sessao, ProdutoService produtos) : this()
   {
       AutorizacaoService.ExigirAdministrador(sessao);
       _sessao = sessao;
       _produtos = produtos;
       lblBoasVindas.Text = $"Olá, {sessao.Username}";
   }

   private void btnProdutos_Click(object? sender, EventArgs e)
   {
       using var janela = new FormProdutos(_sessao, _produtos);
       janela.ShowDialog(this);
   }
   ```
3. Em **`Program.cs`**, logo abaixo de `var autenticacao = new AutenticacaoService(usuarios);`, instancie o repositório e o serviço de produtos e passe `produtoService` ao menu administrativo:
   ```csharp
   var produtos = new ProdutoRepository(banco);
   var produtoService = new ProdutoService(produtos);
   // ... e dentro do while (true):
   using Form janela = sessao.Perfil == PerfilUsuario.Administrador
       ? new FormMenuAdmin(sessao, produtoService)
       : new FormCaixa(sessao);
   ```

---

## 4. Testes Obrigatórios e Erros Comuns (`A17.01`–`A17.05`)

Teste com **`F5`** como Administrador:
1. **Tabela vazia:** grade abre limpa sem exceção.
2. **Após rodar `004-seed-laboratorio-opcional.sql`:** busque `arr`, `CAFÉ`, `A01`, busca vazia, `%`, `_` e apóstrofo `'` — confirmando que caracteres especiais são tratados como texto literal.
3. **Falha de conexão vs Acesso negado:** compare parar o MySQL no XAMPP (aviso amigável) com chamar `produtoService.ListarAsync(sessaoCaixa, "")` (`UnauthorizedAccessException` antes de tocar no banco).

| Erro / Sintoma | Causa provável | Como resolver |
| --- | --- | --- |
| **Colunas aparecem duplicadas na grade (`Id`, `EhNovo`, etc.)** | Faltou `dgvProdutos.AutoGenerateColumns = false;` no construtor. | Coloque `dgvProdutos.AutoGenerateColumns = false;` logo após `InitializeComponent()` em `FormProdutos.cs`. |
| **Coluna aparece em branco** | Erro de digitação em `DataPropertyName` (ex.: `NomeProduto` em vez de `Nome`). | Confira os 5 nomes exatos das propriedades de `Produto` no Editor de Colunas. |

Registre todas as evidências da [Aula 17 no Caderno de Atividades](ATIVIDADES-POR-CONCEITO.md#aula-17) no [Caderno de Evidências](CADERNO-DE-EVIDENCIAS.md).

[Anterior: Aula 16 — Modelo de produtos](16-Modelo-de-Produtos.md) · [Próxima: Aula 18 — Cadastro, edição e inativação](18-Cadastro-de-Produtos.md) · [Índice](README.md)
