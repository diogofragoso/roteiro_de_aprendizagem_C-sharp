# Aula 19 — Reposição de Estoque com Transação Atômica (`MySqlTransaction`) e Auditoria

**Duração:** 3h30. **Pré-requisito:** [Aula 18](18-Cadastro-de-Produtos.md) e ao menos um produto ativo cadastrado. **Entrega:** operação de reposição que incrementa `produto.estoque` atomicamente no SQL e grava a entrada em `movimento_estoque` na mesma transação InnoDB, atribuindo o administrador autenticado como responsável (`A19.01`–`A19.05`).

| Bloco | Minutos | Atividade |
| --- | ---: | --- |
| Retomada | 15 | Conferir saldo inicial `0` dos produtos cadastrados na Aula 18 |
| Explicação | 30 | Transação ACID (`MySqlTransaction`), rollback automático e incremento atômico (`estoque + @qtd`) |
| Construção | 60 | Implementar `ReporEstoqueAsync` e `RegistrarMovimentoAsync` no repositório e serviço |
| Intervalo | 15 | Pausa |
| Prática | 60 | Adicionar os controles de reposição em `FormProdutos` no Designer e auditar no phpMyAdmin |
| Entrega | 30 | Comprovar conciliação matemática (`+10` + `+3` = `13`), recusas e rollback |

---

## 1. Dois Problemas Críticos Que Esta Aula Resolve

### 1.1 Transação ACID no InnoDB (`BeginTransactionAsync` + `CommitAsync`) (`A19.02`)
Uma reposição escreve em **duas tabelas** (`UPDATE produto` e `INSERT INTO movimento_estoque`). Sem transação, uma falha entre os dois comandos aumentaria o estoque sem deixar registro de quem repôs!
Com `await using var transacao = await conexao.BeginTransactionAsync();`:
- **Todos os comandos** recebem a **mesma `conexao` e a mesma `transacao`** (`new MySqlCommand(sql, conexao, transacao)`).
- Se qualquer erro acontecer antes de `await transacao.CommitAsync();`, o descarte `await using` executa **ROLLBACK automático**, devolvendo as duas tabelas ao estado exato anterior!

### 1.2 Incremento Atômico no SQL vs Perda de Atualização (*Lost Update*) (`A19.01`)
Com saldo inicial `0`, se dois administradores repõem `+10` e `+3` no mesmo instante:
- **❌ Errado (somar no C# e enviar `SET estoque = @novo`):** ambos leem `0`; A grava `10`; B grava `3` → **10 unidades sumiram!**
- **✅ Certo (incremento atômico no SQL):** `UPDATE produto SET estoque = estoque + @qtd WHERE id = @id AND ativo = 1 AND estoque <= 2147483647 - @qtd` → o InnoDB bloqueia a linha, soma `+10` (`10`) e depois soma `+3` (**`13`**), além de proteger contra estouro de `INT`!

---

## 2. Código Completo e Compilável desta Etapa

### Passo 1 — Evoluir `Repositories/IProdutoRepository.cs` e `Services/ProdutoService.cs`

```csharp
// Em Repositories/IProdutoRepository.cs (adicione esta assinatura):
Task ReporEstoqueAsync(int id, int quantidade, int usuarioId);
```

```csharp
// Em Services/ProdutoService.cs (adicione este método):
public Task ReporEstoqueAsync(SessaoUsuario sessao, int id, int quantidade)
{
    AutorizacaoService.ExigirAdministrador(sessao);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantidade);
    // O usuarioId vem SEMPRE da SessaoUsuario autenticada, nunca de um campo digitado na tela!
    return _produtos.ReporEstoqueAsync(id, quantidade, sessao.Id);
}
```

### Passo 2 — Implementação Transacional em `Repositories/ProdutoRepository.cs`

Adicione estes dois métodos em **`Repositories/ProdutoRepository.cs`** (`RegistrarMovimentoAsync` é `internal static` porque será reutilizado por `VendaRepository` na Aula 21!):

```csharp
public async Task ReporEstoqueAsync(int id, int quantidade, int usuarioId)
{
    var movimento = new MovimentoEstoque(id, usuarioId, quantidade, "Reposicao");
    await using var conexao = await _banco.OpenConnectionAsync();
    await using var transacao = await conexao.BeginTransactionAsync();

    await using var atualizar = new MySqlCommand("""
        UPDATE produto SET estoque = estoque + @qtd
        WHERE id = @id AND ativo = 1 AND estoque <= 2147483647 - @qtd
        """, conexao, transacao);
    atualizar.Parameters.AddWithValue("id", id);
    atualizar.Parameters.AddWithValue("qtd", quantidade);
    if (await atualizar.ExecuteNonQueryAsync() != 1)
        throw new InvalidOperationException("Produto inexistente, inativo ou com limite de estoque atingido.");

    await RegistrarMovimentoAsync(conexao, transacao, movimento);
    await transacao.CommitAsync();
}

internal static async Task RegistrarMovimentoAsync(MySqlConnection conexao, MySqlTransaction transacao,
    MovimentoEstoque movimento)
{
    await using var cmd = new MySqlCommand("""
        INSERT INTO movimento_estoque(produto_id, usuario_id, quantidade, motivo)
        VALUES (@produto, @usuario, @qtd, @motivo)
        """, conexao, transacao);
    cmd.Parameters.AddWithValue("produto", movimento.ProdutoId);
    cmd.Parameters.AddWithValue("usuario", movimento.UsuarioId);
    cmd.Parameters.AddWithValue("qtd", movimento.Quantidade);
    cmd.Parameters.AddWithValue("motivo", movimento.Motivo);
    await cmd.ExecuteNonQueryAsync();
}
```

### Passo 3 — Adicionar os 3 Controles de Reposição em `Views/FormProdutos` pelo Designer (`Shift+F7`)

Abaixo dos botões CRUD (`btnNovo`..`btnInativar`), arraste os 3 controles finais da tela de produtos:

| Controle | `(Name)` | Propriedades no `F4` | Evento (`⚡`) |
| --- | --- | --- | --- |
| `Label` | `lblReposicao` | `Location = 24; 529`; `Size = 158; 26`; `AutoSize = False`; `Text = Unidades para repor`; `Anchor = Bottom, Left`; `TabIndex = 15` | *(nenhum)* |
| `NumericUpDown` | `numQtdReposicao` | `Location = 186; 527`; `Size = 142; 28`; `Minimum = 1`; `Maximum = 2147483647`; `Value = 1`; `DecimalPlaces = 0`; `ThousandsSeparator = True`; `Anchor = Bottom, Left`; `TabIndex = 16` | *(nenhum)* |
| `Button` | `btnRepor` | `Location = 340; 522`; `Size = 143; 34`; `Text = Repor seleção`; `Anchor = Bottom, Left`; `TabIndex = 17` | `Click` → `btnRepor_Click` |

### Passo 4 — Evento `btnRepor_Click` em `Views/FormProdutos.cs`

Adicione este manipulador dentro de **`Views/FormProdutos.cs`**:

```csharp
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
```

---

## 3. Conciliação de Auditoria no phpMyAdmin e Testes Obrigatórios (`A19.01`–`A19.05`)

1. **Conciliação matemática (`A19.01` e `A19.03`):** selecione um produto ativo com saldo `0`, reponha **`10`** e depois reponha **`3`** → a grade exibe **`13`**. Confira no phpMyAdmin:
   ```sql
   USE marketflow_db;
   SELECT p.codigo, p.estoque, m.quantidade, m.motivo, u.username, m.criado_em
   FROM movimento_estoque m
   JOIN produto p ON p.id = m.produto_id
   JOIN usuario u ON u.id = m.usuario_id
   ORDER BY m.id;
   ```
   A soma das quantidades em `movimento_estoque` (`+10` + `+3` = `13`) bate exatamente com `produto.estoque` e aponta para o administrador logado!
2. **Recusas (`A19.04`–`A19.05`):** teste clicar em **Repor seleção** sobre um produto inativo (recusado na tela e também bloqueado por `AND ativo = 1` no SQL), e valide no serviço que quantidade `0`/`-1` e sessão de `Caixa` são recusadas sem alterar o banco.

Registre todas as evidências da [Aula 19 no Caderno de Atividades](ATIVIDADES-POR-CONCEITO.md#aula-19) no [Caderno de Evidências](CADERNO-DE-EVIDENCIAS.md).

[Anterior: Aula 18 — Cadastro de produtos](18-Cadastro-de-Produtos.md) · [Próxima: Aula 20 — Carrinho do caixa](20-Carrinho-do-Caixa.md) · [Índice](README.md)
