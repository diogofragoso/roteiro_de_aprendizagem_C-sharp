# Aula 21 — Persistência de Venda ACID no MySQL: Snapshot, `GET_LOCK`, `FOR UPDATE` e Idempotência

**Duração:** 3h30. **Pré-requisito:** [Aula 20](20-Carrinho-do-Caixa.md). **Entrega:** tabelas `venda` e `venda_item` criadas no MySQL/XAMPP, polimorfismo de pagamento (`IFormaPagamento`), domínio encapsulado de venda (`ItemVenda`, `Venda`, `RegraVendaException`), DTOs (`PedidoItemDto`, `VendaConfirmadaDto`, `ResumoVendaDto`), `IVendaRepository`, `VendaRepository` transacional e `VendaService` completos com provas reais de concorrência, idempotência e rollback (`A21.01`–`A21.08`).

| Bloco | Minutos | Atividade |
| --- | ---: | --- |
| Retomada | 15 | Revisar que o carrinho da Aula 20 vive na RAM e não reserva estoque no banco |
| Explicação | 30 | Snapshot histórico, `Guid`, `GET_LOCK`/`RELEASE_LOCK`, `FOR UPDATE`, ordenação anti-deadlock |
| Construção | 60 | Paradas 1 e 2: script `003-vendas.sql`, pagamentos, entidades, DTOs e `RegraVendaException` |
| Intervalo | 15 | Pausa |
| Prática | 60 | Paradas 3 e 4: implementar `IVendaRepository`, `VendaRepository`, `VendaService` e ensaios |
| Entrega | 30 | Comprovar idempotência, disputa pelo último item, snapshot histórico e rollback após escrita |

---

## 1. Esquema `003-vendas.sql` e os 5 Pilares de Uma Venda Segura no MySQL/MariaDB

Importe [database/003-vendas.sql](database/003-vendas.sql) no phpMyAdmin (ou execute na aba **SQL** **uma única vez**):

```sql
USE marketflow_db;

-- O cabeçalho guarda o pagamento e o operador. A operação única impede duas vendas com o mesmo identificador.
-- O índice por data apoia as consultas de relatório por período.
CREATE TABLE venda (
    id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    operacao CHAR(36) NOT NULL UNIQUE,
    usuario_id INT NOT NULL,
    forma_pagamento VARCHAR(20) NOT NULL,
    criado_em DATETIME(6) NOT NULL DEFAULT (UTC_TIMESTAMP(6)),
    total DECIMAL(12,2) NOT NULL CHECK (total > 0),
    recebido DECIMAL(12,2) NOT NULL,
    CHECK ((forma_pagamento = 'Dinheiro' AND recebido >= total)
        OR (forma_pagamento = 'PixSimulado' AND recebido = total)),
    FOREIGN KEY (usuario_id) REFERENCES usuario(id),
    INDEX ix_venda_criado_em (criado_em)
) ENGINE=InnoDB;

-- O nome e o preço unitário registram o estado do produto no momento da venda.
-- A chave composta permite uma linha por produto em cada venda.
CREATE TABLE venda_item (
    venda_id INT NOT NULL,
    produto_id INT NOT NULL,
    nome VARCHAR(120) NOT NULL,
    quantidade INT NOT NULL CHECK (quantidade > 0),
    preco_unitario DECIMAL(10,2) NOT NULL CHECK (preco_unitario > 0),
    PRIMARY KEY (venda_id, produto_id),
    FOREIGN KEY (venda_id) REFERENCES venda(id),
    FOREIGN KEY (produto_id) REFERENCES produto(id)
) ENGINE=InnoDB;
```

### Entenda o "Por Quê" de Cada Defesa Antes de Escrever C#
1. **Snapshot Histórico (`A21.01`):** `venda_item` copia `nome` e `preco_unitario` do momento da compra — se o administrador alterar o preço do Arroz amanhã, a venda antiga preserva o preço original!
2. **Autoridade do Preço no Banco (`A21.02`):** `VendaService` envia ao repositório apenas `PedidoItemDto(ProdutoId, Quantidade)` — o preço oficial é relido direto da tabela `produto` dentro da transação!
3. **Idempotência Concorrente com `Guid` + `GET_LOCK` / `RELEASE_LOCK` (`A21.03` e `A21.08`):** se duas requisições simultâneas enviarem o mesmo `Guid operacao`, `BloqueioNomeado.AdquirirAsync` (`GET_LOCK`) serializa ambas; a segunda encontra a venda já gravada em `BuscarOperacaoAsync` e devolve o mesmo `Id` sem cobrar nem baixar estoque duas vezes!
   - **Atenção crítica no MySQL/MariaDB:** `GET_LOCK` pertence à **conexão** (não é liberado pelo `COMMIT` nem pelo `ROLLBACK`!). Por isso chamamos **`BloqueioNomeado.LiberarAsync`** obrigatoriamente dentro do bloco **`finally`**!
4. **Disputa pelo Último Item (`FOR UPDATE`) + Ordenação Anti-Deadlock (`A21.04` e `A21.06`):**
   ```mermaid
   sequenceDiagram
       participant C1 as Caixa 1 (Chave A)
       participant DB as MySQL InnoDB (Produto 5: Estoque = 1)
       participant C2 as Caixa 2 (Chave B)
       C1->>DB: BEGIN + SELECT ... WHERE id=5 FOR UPDATE
       Note over DB: Linha do Produto 5 TRAVADA pelo Caixa 1
       C2->>DB: BEGIN + SELECT ... WHERE id=5 FOR UPDATE
       Note over C2: Caixa 2 AGUARDA a liberacao da linha...
       C1->>DB: Estoque 1 >= 1 -> INSERT venda/item + UPDATE estoque=0 + COMMIT
       DB-->>C1: Venda Confirmada! (Libera bloqueio)
       Note over DB: Caixa 2 le Estoque = 0!
       DB-->>C2: RegraVendaException -> ROLLBACK!
   ```
   Ordenar `itens.OrderBy(item => item.ProdutoId)` garante que todos os caixas travem produtos sempre na mesma ordem crescente, prevenindo *deadlock*!
5. **`cmd.LastInsertedId` (`A21.07`):** lê atomicamente o `AUTO_INCREMENT` gerado naquela sessão (jamais use `SELECT MAX(id)`!).

---

## 2. Construção em quatro etapas

Compile após criar pagamentos e modelos (etapas 1 e 2) e novamente após completar o serviço, o repositório e a composição (etapas 3 e 4). Os pagamentos da primeira etapa usam `Venda.ValorMaximo`, criado na etapa 2.

### Parada 1 — Polimorfismo de Pagamentos (`Models/Pagamentos/`)

Confirme a subpasta **`Pagamentos`** dentro de **`Models`** e crie os 3 arquivos abaixo (aplicando na prática a interface e polimorfismo estudados na Aula 07!):

#### `Models/Pagamentos/IFormaPagamento.cs`
```csharp
namespace MarketFlowApp.Models.Pagamentos;

public interface IFormaPagamento
{
    string Codigo { get; }
    string NomeExibicao { get; }
    void ValidarPagamento(decimal totalVenda, decimal valorInformado);
    decimal CalcularTroco(decimal totalVenda, decimal valorInformado);
}
```

#### `Models/Pagamentos/PagamentoDinheiro.cs`
```csharp
namespace MarketFlowApp.Models.Pagamentos;

public sealed class PagamentoDinheiro : IFormaPagamento
{
    public string Codigo => "Dinheiro";
    public string NomeExibicao => "Dinheiro";

    public void ValidarPagamento(decimal totalVenda, decimal valorInformado)
    {
        if (totalVenda <= 0 || totalVenda > Venda.ValorMaximo || valorInformado < totalVenda
            || valorInformado > Venda.ValorMaximo || decimal.Round(valorInformado, 2) != valorInformado)
            throw new ArgumentException($"Informe um valor em dinheiro válido para o total de {totalVenda:C}.");
    }

    public decimal CalcularTroco(decimal totalVenda, decimal valorInformado)
    {
        ValidarPagamento(totalVenda, valorInformado);
        return valorInformado - totalVenda;
    }
}
```

#### `Models/Pagamentos/PagamentoPixSimulado.cs`
```csharp
namespace MarketFlowApp.Models.Pagamentos;

public sealed class PagamentoPixSimulado : IFormaPagamento
{
    public string Codigo => "PixSimulado";
    public string NomeExibicao => "PIX simulado";

    public void ValidarPagamento(decimal totalVenda, decimal valorInformado)
    {
        if (totalVenda <= 0 || totalVenda > Venda.ValorMaximo || valorInformado != totalVenda
            || decimal.Round(valorInformado, 2) != valorInformado)
            throw new ArgumentException($"Informe exatamente {totalVenda:C} para o PIX simulado.");
    }

    public decimal CalcularTroco(decimal totalVenda, decimal valorInformado)
    {
        ValidarPagamento(totalVenda, valorInformado);
        return 0;
    }
}
```

---

### Parada 2 — Entidades da Venda, Exceção de Domínio e DTOs (`Models/` e `Models/Dtos/`)

#### `Models/RegraVendaException.cs`
Diferencia uma **recusa conhecida de regra de negócio antes do commit** (estoque insuficiente, produto inativo, valor recebido inválido → o caixa pode voltar a editar!) de uma **falha incerta de rede/MySQL** (o caixa entra em estado `Pendente` na Aula 22!):

```csharp
namespace MarketFlowApp.Models;

public sealed class RegraVendaException : InvalidOperationException
{
    public RegraVendaException(string mensagem) : base(mensagem)
    {
    }
}
```

#### `Models/ItemVenda.cs`
```csharp
namespace MarketFlowApp.Models;

public sealed class ItemVenda
{
    public ItemVenda(Produto produto, int quantidade)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(produto.Id);
        produto.GarantirDisponibilidade(quantidade);
        ProdutoId = produto.Id;
        Nome = produto.Nome;
        PrecoUnitario = produto.Preco;
        Quantidade = quantidade;
    }

    public int ProdutoId { get; private set; }
    public string Nome { get; private set; }
    public decimal PrecoUnitario { get; private set; }
    public int Quantidade { get; private set; }
    public decimal Subtotal => PrecoUnitario * Quantidade;
}
```

#### `Models/Venda.cs`
```csharp
using MarketFlowApp.Models.Pagamentos;

namespace MarketFlowApp.Models;

public sealed class Venda : EntidadeBase
{
    public const decimal ValorMaximo = 9_999_999_999.99m;

    public Venda(Guid operacao, int usuarioId, IEnumerable<ItemVenda> itens,
        IFormaPagamento formaPagamento, decimal recebido) : base(0)
    {
        if (operacao == Guid.Empty)
            throw new ArgumentException("Identificador da operação inválido.", nameof(operacao));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(usuarioId);
        Itens = Array.AsReadOnly(itens.ToArray());
        if (Itens.Select(item => item.ProdutoId).Distinct().Count() != Itens.Count)
            throw new ArgumentException("Agrupe os produtos repetidos na venda.");

        Total = Itens.Sum(item => item.Subtotal);
        if (Total <= 0 || Total > ValorMaximo)
            throw new InvalidOperationException("O total da venda está fora dos limites.");
        formaPagamento.ValidarPagamento(Total, recebido);
        Operacao = operacao;
        UsuarioId = usuarioId;
        FormaPagamento = formaPagamento.Codigo;
        Recebido = recebido;
    }

    public Guid Operacao { get; private set; }
    public int UsuarioId { get; private set; }
    public IReadOnlyList<ItemVenda> Itens { get; }
    public string FormaPagamento { get; private set; }
    public decimal Total { get; private set; }
    public decimal Recebido { get; private set; }
}
```

#### Os 3 DTOs de Venda em `Models/Dtos/`:
```csharp
// Models/Dtos/PedidoItemDto.cs (NÃO carrega preço da tela!)
namespace MarketFlowApp.Models.Dtos;

public sealed record PedidoItemDto(int ProdutoId, int Quantidade);
```

```csharp
// Models/Dtos/VendaConfirmadaDto.cs
namespace MarketFlowApp.Models.Dtos;

public sealed record VendaConfirmadaDto(int Id, decimal Total, decimal Recebido, string FormaPagamento)
{
    public decimal Troco => Recebido - Total;
}
```

```csharp
// Models/Dtos/ResumoVendaDto.cs (também usado no relatório da Aula 23)
namespace MarketFlowApp.Models.Dtos;

public sealed record ResumoVendaDto(int Id, DateTime CriadoEmUtc, string Username, string FormaPagamento, decimal Total);
```

Pressione **`Ctrl+Shift+B`** antes de avançar para a Parada 3!

---

### Parada 3 — Contrato `IVendaRepository` e Serviço `VendaService`

#### `Repositories/IVendaRepository.cs` (Versão da Aula 21; `RelatorioAsync` entra na Aula 23)
```csharp
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Models.Pagamentos;

namespace MarketFlowApp.Repositories;

public interface IVendaRepository
{
    Task<VendaConfirmadaDto> FinalizarVendaAsync(Guid operacao, int usuarioId,
        IReadOnlyList<PedidoItemDto> itens, IFormaPagamento formaPagamento, decimal recebido);
}
```

#### Evolução de `Services/VendaService.cs`
```csharp
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Models.Pagamentos;
using MarketFlowApp.Repositories;

namespace MarketFlowApp.Services;

public sealed class VendaService
{
    private readonly IVendaRepository _vendas;
    private readonly IProdutoRepository _produtos;

    public VendaService(IVendaRepository vendas, IProdutoRepository produtos)
    {
        _vendas = vendas;
        _produtos = produtos;
    }

    public Task<Produto?> BuscarProdutoAsync(SessaoUsuario sessao, string codigo)
    {
        AutorizacaoService.ExigirCaixa(sessao);
        codigo = codigo.Trim();
        if (codigo.Length is < 1 or > 30)
            throw new ArgumentException("Informe um código de 1 a 30 caracteres.");
        return _produtos.BuscarCodigoAsync(codigo);
    }

    public Task<VendaConfirmadaDto> FinalizarVendaAsync(SessaoUsuario sessao, Guid operacao,
        IReadOnlyList<ItemCarrinho> itens, IFormaPagamento formaPagamento, decimal recebido)
    {
        AutorizacaoService.ExigirCaixa(sessao);
        if (operacao == Guid.Empty || itens.Count == 0 || itens.Any(item => item.Quantidade <= 0)
            || itens.Select(item => item.ProdutoId).Distinct().Count() != itens.Count)
            throw new RegraVendaException("Adicione itens válidos e agrupe os produtos repetidos antes de finalizar.");

        var pedidos = itens.Select(item => new PedidoItemDto(item.ProdutoId, item.Quantidade)).ToArray();
        return _vendas.FinalizarVendaAsync(operacao, sessao.Id, pedidos, formaPagamento, recebido);
    }
}
```

---

### Parada 4 — `Repositories/VendaRepository.cs` Transacional Completo + `Program.cs`

```csharp
using MarketFlowApp.Infrastructure;
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Models.Pagamentos;
using MySqlConnector;

namespace MarketFlowApp.Repositories;

public sealed class VendaRepository : IVendaRepository
{
    private readonly MySqlDataSource _banco;

    public VendaRepository(MySqlDataSource banco) => _banco = banco;

    public async Task<VendaConfirmadaDto> FinalizarVendaAsync(Guid operacao, int usuarioId,
        IReadOnlyList<PedidoItemDto> itens, IFormaPagamento formaPagamento, decimal recebido)
    {
        string chave = $"marketflow:venda:{operacao:D}";
        await using var conexao = await _banco.OpenConnectionAsync();
        await BloqueioNomeado.AdquirirAsync(conexao, chave);
        try
        {
            await using var transacao = await conexao.BeginTransactionAsync();
            var confirmada = await BuscarOperacaoAsync(conexao, transacao, operacao, usuarioId);
            if (confirmada is not null)
                return confirmada;

            var confirmados = new List<ItemVenda>();
            foreach (var item in itens.OrderBy(item => item.ProdutoId))
            {
                await using var cmd = new MySqlCommand("""
                    SELECT id, codigo, nome, preco, estoque, ativo FROM produto WHERE id = @id FOR UPDATE
                    """, conexao, transacao);
                cmd.Parameters.AddWithValue("id", item.ProdutoId);
                await using var leitor = await cmd.ExecuteReaderAsync();
                if (!await leitor.ReadAsync())
                    throw new RegraVendaException("Um produto do carrinho foi removido.");
                var produto = ProdutoRepository.Ler(leitor);
                if (!produto.Ativo || produto.Estoque < item.Quantidade)
                    throw new RegraVendaException($"Produto {produto.Codigo} inativo ou com estoque insuficiente.");
                confirmados.Add(new ItemVenda(produto, item.Quantidade));
            }

            Venda venda;
            try
            {
                venda = new Venda(operacao, usuarioId, confirmados, formaPagamento, recebido);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                throw new RegraVendaException(ex.Message);
            }

            int vendaId = await InserirVendaAsync(conexao, transacao, venda);
            foreach (var item in venda.Itens)
            {
                await using (var cmdItem = new MySqlCommand("""
                    INSERT INTO venda_item(venda_id, produto_id, nome, quantidade, preco_unitario)
                    VALUES (@venda, @produto, @nome, @qtd, @preco)
                    """, conexao, transacao))
                {
                    cmdItem.Parameters.AddWithValue("venda", vendaId);
                    cmdItem.Parameters.AddWithValue("produto", item.ProdutoId);
                    cmdItem.Parameters.AddWithValue("nome", item.Nome);
                    cmdItem.Parameters.AddWithValue("qtd", item.Quantidade);
                    cmdItem.Parameters.AddWithValue("preco", item.PrecoUnitario);
                    await cmdItem.ExecuteNonQueryAsync();
                }

                await using (var cmdEstoque = new MySqlCommand("""
                    UPDATE produto SET estoque = estoque - @qtd
                    WHERE id = @produto AND estoque >= @qtd
                    """, conexao, transacao))
                {
                    cmdEstoque.Parameters.AddWithValue("produto", item.ProdutoId);
                    cmdEstoque.Parameters.AddWithValue("qtd", item.Quantidade);
                    if (await cmdEstoque.ExecuteNonQueryAsync() != 1)
                        throw new RegraVendaException($"Estoque insuficiente ao baixar o produto {item.Nome}.");
                }

                var movimento = new MovimentoEstoque(item.ProdutoId, venda.UsuarioId, -item.Quantidade, "Venda");
                await ProdutoRepository.RegistrarMovimentoAsync(conexao, transacao, movimento);
            }
            await transacao.CommitAsync();
            return new VendaConfirmadaDto(vendaId, venda.Total, venda.Recebido, venda.FormaPagamento);
        }
        finally
        {
            await BloqueioNomeado.LiberarAsync(conexao, chave);
        }
    }

    private static async Task<VendaConfirmadaDto?> BuscarOperacaoAsync(MySqlConnection conexao,
        MySqlTransaction transacao, Guid operacao, int usuarioId)
    {
        await using var cmd = new MySqlCommand("""
            SELECT id, usuario_id, total, recebido, forma_pagamento FROM venda WHERE operacao = @operacao
            """, conexao, transacao);
        cmd.Parameters.AddWithValue("operacao", operacao.ToString("D"));
        await using var leitor = await cmd.ExecuteReaderAsync();
        if (!await leitor.ReadAsync())
            return null;
        if (leitor.GetInt32(1) != usuarioId)
            throw new RegraVendaException("Esta operação pertence a outra sessão de caixa.");
        return new VendaConfirmadaDto(leitor.GetInt32(0), leitor.GetDecimal(2), leitor.GetDecimal(3), leitor.GetString(4));
    }

    private static async Task<int> InserirVendaAsync(MySqlConnection conexao, MySqlTransaction transacao, Venda venda)
    {
        await using var cmd = new MySqlCommand("""
            INSERT INTO venda(operacao, usuario_id, forma_pagamento, total, recebido)
            VALUES (@operacao, @usuario, @forma, @total, @recebido)
            """, conexao, transacao);
        cmd.Parameters.AddWithValue("operacao", venda.Operacao.ToString("D"));
        cmd.Parameters.AddWithValue("usuario", venda.UsuarioId);
        cmd.Parameters.AddWithValue("forma", venda.FormaPagamento);
        cmd.Parameters.AddWithValue("total", venda.Total);
        cmd.Parameters.AddWithValue("recebido", venda.Recebido);
        await cmd.ExecuteNonQueryAsync();
        return checked((int)cmd.LastInsertedId);
    }
}
```

Em **`Program.cs`**, atualize a criação do serviço:
```csharp
var vendaService = new VendaService(new VendaRepository(banco), produtos);
```

---

## 3. Laboratório Executável de Transação, Idempotência e Concorrência (`A21.01`–`A21.08`)

Na Aula 20 o `FormCaixa` montou o carrinho; o botão visual `btnFinalizarVenda` entrará na Aula 22. Para exercitar **agora mesmo e de forma 100% autônoma** o seu próprio `VendaService` e `VendaRepository` no MySQL do XAMPP:

1. Crie um **Aplicativo de Console** separado (fora da pasta `src/MarketFlowApp`, como nas Aulas 16 e 20) com `<TargetFramework>net8.0-windows</TargetFramework>` e adicione **Referência de Projeto** ao seu `MarketFlowApp`.
2. Copie o seu `appsettings.local.json` para a pasta desse console com `<None Update="appsettings.local.json" CopyToOutputDirectory="PreserveNewest" />` no `.csproj` (ou defina `MARKETFLOW_DB` no terminal).
3. Cole o `Program.cs` abaixo e execute — ele usa as contas que você já criou nas Aulas 14 e 15 sem gravar senhas no código:

```csharp
using MarketFlowApp.Infrastructure;
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Models.Pagamentos;
using MarketFlowApp.Repositories;
using MarketFlowApp.Services;

Console.Write("Usuário Administrador: ");
string userAdmin = Console.ReadLine() ?? "";
Console.Write("Senha Administrador: ");
string senhaAdmin = Console.ReadLine() ?? "";
Console.Write("Usuário Caixa: ");
string userCaixa = Console.ReadLine() ?? "";
Console.Write("Senha Caixa: ");
string senhaCaixa = Console.ReadLine() ?? "";

using var banco = BancoDados.Criar();
var usuarios = new UsuarioRepository(banco);
var produtos = new ProdutoRepository(banco);
var vendas = new VendaRepository(banco);
var autenticacao = new AutenticacaoService(usuarios);
var produtoService = new ProdutoService(produtos);
var vendaService = new VendaService(vendas, produtos);

var admin = await autenticacao.EntrarAsync(userAdmin, senhaAdmin)
    ?? throw new InvalidOperationException("Credenciais de Administrador inválidas.");
var caixa = await autenticacao.EntrarAsync(userCaixa, senhaCaixa)
    ?? throw new InvalidOperationException("Credenciais de Caixa inválidas.");

// Prepara produto exclusivo com 2 unidades em estoque:
string codigo = "E21-" + Guid.NewGuid().ToString("N")[..8];
await produtoService.SalvarAsync(admin, 0, codigo, "Café Ensaio Original", 10.00m);
var produto = await produtos.BuscarCodigoAsync(codigo) ?? throw new Exception("Produto ausente.");
await produtoService.ReporEstoqueAsync(admin, produto.Id, 2);

var itens = new[] { new ItemCarrinho(await produtos.BuscarCodigoAsync(codigo) ?? produto, 1) };
var dinheiro = new PagamentoDinheiro();
var pix = new PagamentoPixSimulado();

// 1. Idempotência concorrente com o MESMO Guid (A21.03 e A21.08):
Guid mesmaOperacao = Guid.NewGuid();
var repetidas = await Task.WhenAll(
    vendaService.FinalizarVendaAsync(caixa, mesmaOperacao, itens, dinheiro, 15.00m),
    vendaService.FinalizarVendaAsync(caixa, mesmaOperacao, itens, dinheiro, 15.00m));
Console.WriteLine($"[Idempotência] IDs iguais ({repetidas[0].Id} == {repetidas[1].Id}), Troco: {repetidas[0].Troco:C}");

// 2. Disputa concorrente pela ÚLTIMA unidade com Guids distintos (A21.06):
async Task<VendaConfirmadaDto?> DisputarUltimaAsync()
{
    try { return await vendaService.FinalizarVendaAsync(caixa, Guid.NewGuid(), itens, pix, 10.00m); }
    catch (RegraVendaException ex) { Console.WriteLine($"[Recusa esperada] {ex.Message}"); return null; }
}
var disputa = await Task.WhenAll(DisputarUltimaAsync(), DisputarUltimaAsync());
int confirmadas = disputa.Count(v => v is not null);
int saldoFinal = (await produtos.BuscarCodigoAsync(codigo))!.Estoque;
Console.WriteLine($"[Concorrência] Confirmadas: {confirmadas} (esperado: 1) | Saldo final: {saldoFinal} (esperado: 0)");

// 3. Altera nome e preço atuais para comprovar snapshot em venda_item (A21.01):
await produtoService.SalvarAsync(admin, produto.Id, codigo, "Café Reajustado", 19.90m);
Console.WriteLine($"[Snapshot] Confira no phpMyAdmin: SELECT * FROM venda_item WHERE produto_id = {produto.Id}; (permanece R$ 10,00!)");
```

> [!TIP]
> **Em laboratório conduzido pelo professor:** o docente também pode executar a suíte completa de integração em uma base MariaDB descartável vazia usando `--integracao` (construída na [Aula 25](25-Testes-e-Publicacao.md)).

Confira e registre os quatro comportamentos obrigatórios no phpMyAdmin e no caderno:
1. **Snapshot histórico (`A21.01`):** mesmo após alterar o cadastro para `"Café Reajustado"` / `19,90`, `SELECT * FROM venda_item WHERE produto_id = ...;` preserva `"Café Ensaio Original"` e `10.00`.
2. **Idempotência (`A21.03` e `A21.08`):** duas chamadas concorrentes com o **mesmo `Guid`** retornam o **mesmo `Id`** e baixam apenas **1** unidade (`2 → 1`).
3. **Disputa pelo último item (`A21.06`):** sobre a unidade restante (`1`), dois `Guid`s distintos resultam em **1 confirmação e 1 `RegraVendaException`**, saldo final `0` e zero cabeçalhos órfãos em `venda`.
4. **Rollback após escrita (`A21.05`):** aplique temporariamente o gatilho `trg_falha_movimento_venda` de [VALIDACAO-MANUAL.md](VALIDACAO-MANUAL.md#rollback-de-venda-após-escrita) (e remova-o ao concluir com `DROP TRIGGER IF EXISTS trg_falha_movimento_venda;`), comprovando que o `INSERT` de cabeçalho, o `INSERT` de item e o `UPDATE` de estoque são integralmente desfeitos quando o movimento de saída falha!

Registre todas as evidências da [Aula 21 no Caderno de Atividades](ATIVIDADES-POR-CONCEITO.md#aula-21) no [Caderno de Evidências](CADERNO-DE-EVIDENCIAS.md).

[Anterior: Aula 20 — Carrinho do caixa](20-Carrinho-do-Caixa.md) · [Próxima: Aula 22 — Finalização, troco e estados](22-Finalizacao-e-Troco.md) · [Índice](README.md)
