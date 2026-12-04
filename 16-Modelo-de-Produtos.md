# Aula 16 — Modelo Rico de Produtos, Regras de Domínio e Testes com Fake em Memória

**Duração:** 3h30. **Pré-requisito:** [Aula 15](15-Sessao-e-Perfis.md). **Entrega:** tabelas `produto` e `movimento_estoque` criadas no MySQL/XAMPP, entidades encapsuladas `Produto` (herdando `EntidadeBase`) e `MovimentoEstoque`, contrato `IProdutoRepository`, serviço `ProdutoService` e suíte de testes de fronteira com repositório Fake em memória (`A16.01`–`A16.05`).

| Bloco | Minutos | Atividade |
| --- | ---: | --- |
| Retomada | 15 | Revisar `EntidadeBase`, autorização e as 5 camadas da Aula 08 |
| Explicação | 30 | PK/FK no InnoDB, saldo vs histórico, `DECIMAL(10,2)`, encapsulamento forte e dublê Fake |
| Construção | 60 | Aplicar `002-produtos-estoque.sql`, criar `Produto`, `MovimentoEstoque` e `IProdutoRepository` |
| Intervalo | 15 | Pausa |
| Prática | 60 | Implementar `ProdutoService` e testar todas as fronteiras com `FakeProdutoRepository` |
| Entrega | 30 | Comprovar preservação de estado após recusa, contador de chamadas e diagrama ER |

---

## 1. Modelagem Relacional (`002-produtos-estoque.sql`) Dissecada (`A16.01`)

```mermaid
erDiagram
    USUARIO ||--o{ MOVIMENTO_ESTOQUE : "registra"
    PRODUTO ||--o{ MOVIMENTO_ESTOQUE : "possui"
    USUARIO {
        int id PK
        varchar username UK
    }
    PRODUTO {
        int id PK
        varchar codigo UK
        varchar nome
        decimal preco
        int estoque
        boolean ativo
    }
    MOVIMENTO_ESTOQUE {
        bigint id PK
        int produto_id FK
        int usuario_id FK
        int quantidade
        varchar motivo
        datetime criado_em
    }
```

Importe [database/002-produtos-estoque.sql](database/002-produtos-estoque.sql) no phpMyAdmin (ou execute o bloco abaixo na aba **SQL** **uma única vez**):

```sql
USE marketflow_db;

-- Cada código é único. Um produto novo começa ativo e com estoque zero por padrão.
CREATE TABLE produto (
    id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    codigo VARCHAR(30) NOT NULL UNIQUE CHECK (CHAR_LENGTH(TRIM(codigo)) >= 1),
    nome VARCHAR(120) NOT NULL CHECK (CHAR_LENGTH(TRIM(nome)) >= 2),
    preco DECIMAL(10,2) NOT NULL CHECK (preco > 0),
    estoque INT NOT NULL DEFAULT 0 CHECK (estoque >= 0),
    ativo BOOLEAN NOT NULL DEFAULT TRUE CHECK (ativo IN (0, 1))
) ENGINE=InnoDB;

-- O histórico identifica produto, usuário e horário UTC. A quantidade representa a variação do saldo.
-- As chaves estrangeiras exigem que o usuário e o produto referenciados existam.
CREATE TABLE movimento_estoque (
    id BIGINT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    produto_id INT NOT NULL,
    usuario_id INT NOT NULL,
    quantidade INT NOT NULL,
    motivo VARCHAR(20) NOT NULL,
    criado_em DATETIME(6) NOT NULL DEFAULT (UTC_TIMESTAMP(6)),
    CHECK ((motivo = 'Reposicao' AND quantidade > 0) OR (motivo = 'Venda' AND quantidade < 0)),
    FOREIGN KEY (produto_id) REFERENCES produto(id),
    FOREIGN KEY (usuario_id) REFERENCES usuario(id)
) ENGINE=InnoDB;
```

### Os 4 Motivos de Engenharia dessa Modelagem
1. **Saldo (`produto.estoque`) vs Histórico (`movimento_estoque`):** o saldo responde rápido *"quantas unidades temos agora?"*; o histórico audita *quem*, *quando* (`UTC_TIMESTAMP(6)`), *quanto* (`+` entrada ou `-` saída) e *por quê* (`Reposicao` ou `Venda`).
2. **Todo produto nasce com `estoque = 0` (`DEFAULT 0`):** não deixamos digitar estoque solto no cadastro, para que toda entrada física passe por uma reposição auditada (Aula 19).
3. **Exclusão lógica (`ativo = 0`):** nunca apagamos produtos com `DELETE`, preservando a integridade das vendas históricas (Aula 21).
4. **Código textual e `DECIMAL(10,2)` (`A16.02`):** `VARCHAR(30)` preserva zeros à esquerda (`"000123"`); `DECIMAL(10,2)` comporta exatamente 8 dígitos inteiros + 2 decimais (máximo exato **`99.999.999,99`**).

Confira no phpMyAdmin: `SELECT id, codigo, nome, preco, estoque, ativo FROM produto;` (deve devolver 0 linhas).

---

## 2. POO na Prática: Por Que `Produto` É Uma Entidade Rica e Não Um "Saco de Dados"? (`A16.02`–`A16.03`)

Em vez de espalhar `if`s soltos por telas e serviços, **a própria classe `Produto` protege suas invariantes**:
- Herda `Id` e `EhNovo` de **`EntidadeBase`**.
- Todas as propriedades têm **`private set`**: ninguém fora de `Produto` consegue fazer `produto.Preco = -50m;` nem `produto.Estoque = -10;`!
- O método `AtualizarCadastro(codigo, nome, preco)` **valida os três campos antes de atribuir qualquer propriedade**: se o nome for válido mas o preço tiver 3 casas decimais (`1.999m`, detectado por `decimal.Round(preco, 2) != preco`), uma `ArgumentException` é lançada e **o produto mantém intactos o código, o nome e o preço anteriores**!

---

## 3. Código Completo e Compilável desta Etapa (4 Arquivos + Testes com Fake)

### Arquivo 1: `Models/Produto.cs`

```csharp
namespace MarketFlowApp.Models;

public sealed class Produto : EntidadeBase
{
    public const decimal PrecoMaximo = 99_999_999.99m;

    public Produto(int id, string codigo, string nome, decimal preco, int estoque = 0, bool ativo = true)
        : base(id)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(estoque);
        AtualizarCadastro(codigo, nome, preco);
        Estoque = estoque;
        Ativo = ativo;
    }

    public string Codigo { get; private set; } = string.Empty;
    public string Nome { get; private set; } = string.Empty;
    public decimal Preco { get; private set; }
    public int Estoque { get; private set; }
    public bool Ativo { get; private set; }

    public void AtualizarCadastro(string codigo, string nome, decimal preco)
    {
        codigo = codigo.Trim();
        nome = nome.Trim();
        if (codigo.Length is < 1 or > 30)
            throw new ArgumentException("Informe um código de 1 a 30 caracteres.");
        if (nome.Length is < 2 or > 120)
            throw new ArgumentException("Informe um nome de 2 a 120 caracteres.");
        if (preco <= 0 || preco > PrecoMaximo || decimal.Round(preco, 2) != preco)
            throw new ArgumentException("Informe um preço positivo com até duas casas decimais.");
        Codigo = codigo;
        Nome = nome;
        Preco = preco;
    }

    public void Ativar() => Ativo = true;

    public void Inativar() => Ativo = false;

    public void GarantirDisponibilidade(int quantidade)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantidade);
        if (!Ativo || quantidade > Estoque)
            throw new InvalidOperationException($"Produto {Codigo} inativo ou com estoque insuficiente.");
    }

    public void ReporEstoque(int quantidade)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantidade);
        if (!Ativo || quantidade > int.MaxValue - Estoque)
            throw new InvalidOperationException("O produto está inativo ou a reposição ultrapassa o limite de estoque.");
        Estoque += quantidade;
    }

    public void BaixarEstoque(int quantidade)
    {
        GarantirDisponibilidade(quantidade);
        Estoque -= quantidade;
    }
}
```

### Arquivo 2: `Models/MovimentoEstoque.cs`

```csharp
namespace MarketFlowApp.Models;

public sealed class MovimentoEstoque
{
    public MovimentoEstoque(int produtoId, int usuarioId, int quantidade, string motivo)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(produtoId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(usuarioId);
        if (!(motivo == "Reposicao" && quantidade > 0 || motivo == "Venda" && quantidade < 0))
            throw new ArgumentException("A quantidade deve ser positiva na reposição e negativa na venda.");
        ProdutoId = produtoId;
        UsuarioId = usuarioId;
        Quantidade = quantidade;
        Motivo = motivo;
    }

    public int ProdutoId { get; private set; }
    public int UsuarioId { get; private set; }
    public int Quantidade { get; private set; }
    public string Motivo { get; private set; }
}
```

### Arquivo 3: `Repositories/IProdutoRepository.cs` (Contrato Inicial da Aula 16)

```csharp
using MarketFlowApp.Models;

namespace MarketFlowApp.Repositories;

public interface IProdutoRepository
{
    Task SalvarAsync(Produto produto);
}
```

### Arquivo 4: `Services/ProdutoService.cs` (Versão Inicial — Evoluirá nas Aulas 17–19)

```csharp
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Repositories;

namespace MarketFlowApp.Services;

public sealed class ProdutoService
{
    private readonly IProdutoRepository _produtos;

    public ProdutoService(IProdutoRepository produtos) => _produtos = produtos;

    public Task SalvarAsync(SessaoUsuario sessao, int id, string codigo, string nome, decimal preco)
    {
        AutorizacaoService.ExigirAdministrador(sessao);
        return _produtos.SalvarAsync(new Produto(id, codigo, nome, preco));
    }
}
```

---

## 4. Laboratório de Fronteiras com Fake em Memória (`A16.04`)

Graças à interface `IProdutoRepository`, podemos testar todas as validações de `Produto` e `ProdutoService` **sem conectar ao MySQL** usando um dublê **Fake** (`Task.CompletedTask`). Crie um **Aplicativo de Console** de exercício fora da pasta `src/MarketFlowApp`, com `TargetFramework` igual a `net8.0-windows`. Em **Dependências → Adicionar Referência de Projeto**, referencie o `MarketFlowApp` da Aula 16. Substitua o `Program.cs` desse console pelo bloco abaixo e execute o console. Mantenha o exercício fora da solução principal ou retire-o da solução após registrar o resultado. A partir da Aula 17, o contrato ganha novos métodos e este Fake parcial serve apenas para a versão da Aula 16.

```csharp
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Repositories;
using MarketFlowApp.Services;

var fake = new ProdutoEmMemoriaTeste();
var servico = new ProdutoService(fake);
var admin = new SessaoUsuario(1, "admin", PerfilUsuario.Administrador);
var caixa = new SessaoUsuario(2, "caixa", PerfilUsuario.Caixa);

// 1. Caso VÁLIDO com espaços externos -> normaliza e chama o Fake (Chamadas = 1):
await servico.SalvarAsync(admin, 0, " 000123 ", " Arroz ", 25.90m);
if (fake.Chamadas != 1 || fake.UltimoProduto?.Codigo != "000123" || fake.UltimoProduto.Nome != "Arroz")
    throw new Exception("Falha no caso válido / Trim!");

// 2. Prova de preservação de estado em edição parcial inválida:
var prod = new Produto(1, "A", "Arroz", 2m);
try { prod.AtualizarCadastro("B", "Feijão", 1.999m); throw new Exception("Deveria falhar!"); }
catch (ArgumentException) { /* Esperado! */ }
if (prod.Codigo != "A" || prod.Nome != "Arroz" || prod.Preco != 2m)
    throw new Exception("Estado do produto foi corrompido após exceção!");

// 3. Casos de FRONTEIRA INVÁLIDOS -> NENHUM pode incrementar fake.Chamadas!
async Task ExigirErroAsync<TEx>(Func<Task> acao, string caso) where TEx : Exception
{
    try { await acao(); throw new Exception($"Deveria recusar: {caso}"); }
    catch (TEx) { Console.WriteLine($"[OK] Recusou: {caso}"); }
}

await ExigirErroAsync<ArgumentException>(() => servico.SalvarAsync(admin, 0, "000123", "Arroz", 0m), "preço 0");
await ExigirErroAsync<ArgumentException>(() => servico.SalvarAsync(admin, 0, "000123", "Arroz", 1.999m), "3 casas decimais");
await ExigirErroAsync<ArgumentException>(() => servico.SalvarAsync(admin, 0, "000123", "Arroz", 100_000_000m), "acima do máximo");
await ExigirErroAsync<ArgumentOutOfRangeException>(() => servico.SalvarAsync(admin, -1, "000123", "Arroz", 10m), "ID negativo");
await ExigirErroAsync<ArgumentException>(() => servico.SalvarAsync(admin, 0, "", "Arroz", 10m), "código vazio");
await ExigirErroAsync<ArgumentException>(() => servico.SalvarAsync(admin, 0, new string('1', 31), "Arroz", 10m), "código 31 chars");
await ExigirErroAsync<ArgumentException>(() => servico.SalvarAsync(admin, 0, "1", "A", 10m), "nome 1 char");
await ExigirErroAsync<ArgumentException>(() => servico.SalvarAsync(admin, 0, "1", new string('A', 121), 10m), "nome 121 chars");
await ExigirErroAsync<UnauthorizedAccessException>(() => servico.SalvarAsync(caixa, 0, "000123", "Arroz", 10m), "sessão Caixa");

// 4. Limites máximos e mínimos válidos:
await servico.SalvarAsync(admin, 0, new string('1', 30), new string('A', 120), Produto.PrecoMaximo);
await servico.SalvarAsync(admin, 0, "1", "AB", 0.01m);

if (fake.Chamadas != 3)
    throw new Exception($"Esperava 3 chamadas válidas, mas ocorreram {fake.Chamadas}!");
Console.WriteLine("Todas as fronteiras de Produto e ProdutoService passaram!");

sealed class ProdutoEmMemoriaTeste : IProdutoRepository
{
    public int Chamadas { get; private set; }
    public Produto? UltimoProduto { get; private set; }

    public Task SalvarAsync(Produto produto)
    {
        Chamadas++;
        UltimoProduto = produto;
        return Task.CompletedTask;
    }
}
```

---

## 5. Erros Comuns (❌ Errado vs ✅ Certo)

| Erro / Sintoma | Causa provável | Como resolver |
| --- | --- | --- |
| **Alterou `Nome` antes de validar `Preco` em `AtualizarCadastro`** | Se `Preco` falhar com exceção, o objeto fica meio-alterado! | Valide **todos** os parâmetros primeiro e só atribua `Codigo`, `Nome` e `Preco` nas últimas linhas. |
| **Preço `1.999m` foi arredondado silenciosamente para `2.00m`** | Usou `Math.Round` para corrigir o valor em vez de rejeitar. | Use `decimal.Round(preco, 2) != preco` e lance `ArgumentException`. |

Registre todas as evidências da [Aula 16 no Caderno de Atividades](ATIVIDADES-POR-CONCEITO.md#aula-16) no [Caderno de Evidências](CADERNO-DE-EVIDENCIAS.md).

[Anterior: Aula 15 — Sessão e perfis](15-Sessao-e-Perfis.md) · [Próxima: Aula 17 — Consulta de produtos](17-Consulta-de-Produtos.md) · [Índice](README.md)
