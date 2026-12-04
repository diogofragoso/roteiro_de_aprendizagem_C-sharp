# Aula 25 — Verificação Automatizada com Fakes, Roteiro Manual e Publicação no Visual Studio 2022

**Duração:** 3h30. **Pré-requisito:** [Aula 24](24-Cadastro-de-Usuarios.md). **Entrega:** projeto console `MarketFlowApp.Verificacoes` criado na solução `MarketFlow.sln` executando todas as asserções offline (POO, polimorfismo, carrinho, serviços, configuração e construção dos 6 formulários), prova de regressão, roteiro manual em dupla e executável autocontido (`win-x64`) funcionando fora do Visual Studio 2022 (`A25.01`–`A25.06`).

| Bloco | Minutos | Atividade |
| --- | ---: | --- |
| Retomada | 15 | Conferir o fluxo completo do MarketFlow rodando no VS 2022 + XAMPP |
| Explicação | 30 | Pirâmide de verificação (Build, Fakes, Integração MySQL, UI), `Release` e RID `win-x64` |
| Construção | 60 | Criar `MarketFlowApp.Verificacoes`, os 3 Fakes e a suíte de asserções + prova de regressão |
| Intervalo | 15 | Pausa |
| Prática | 60 | Executar roteiro manual em dupla, publicar pelo assistente do VS 2022 e rodar `.exe` |
| Entrega | 30 | Demonstrar aplicativo fora da IDE, explicar uma transação/camada e registrar limites |

---

## 1. O Que Cada Camada de Verificação Comprova — E o Que NÃO Comprova (`A25.01`)

| Camada | O que comprova | O que **NÃO** comprova |
| --- | --- | --- |
| **Build `Release`** | Sintaxe, tipos, `Nullable` e contratos compatíveis. | Não prova regras de negócio nem SQL. |
| **Verificações com Fakes (Offline)** | Encapsulamento de `Produto`, `Carrinho`, `Venda`, polimorfismo `IFormaPagamento`, `AutenticacaoService`, `ProdutoService`, `VendaService` e construtores dos 6 formulários. | Não prova `GET_LOCK`, `FOR UPDATE`, rollback InnoDB nem constraints SQL. |
| **Integração no MySQL (`--integracao`)** | Atomicidade, rollback após escrita, disputa pelo último item, idempotência concorrente e relatório UTC. | Não prova navegação pelo teclado (`Tab`/`Enter`) nem usabilidade visual. |
| **Teste Manual em Dupla** | Fluxo visual no Windows, mensagens amigáveis, teclado e execução do `.exe` fora do VS 2022. | Lento para repetir dezenas de fronteiras a cada alteração no código. |

---

## 2. Criando o Projeto `MarketFlowApp.Verificacoes` no Visual Studio 2022 (`A25.02`)

### Passo 1 — Adicionar o Novo Projeto à Solução `MarketFlow.sln`
1. No **Gerenciador de Soluções**, clique com o botão direito na **Solução `MarketFlow`** → **Adicionar → Novo Projeto...**.
2. Escolha **Aplicativo de Console** (C#, .NET 8) → nomeie **`MarketFlowApp.Verificacoes`** (defina **Local** como a pasta `tests` na raiz da solução; o modelo cria `tests/MarketFlowApp.Verificacoes`) → **Criar**.
3. **PASSO OBRIGATÓRIO (`NU1201`):** dê duplo clique em **`MarketFlowApp.Verificacoes`** para abrir o `.csproj` e altere `<TargetFramework>` de `net8.0` para **`net8.0-windows`** (para poder referenciar o projeto Windows Forms `MarketFlowApp`!):

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

4. Clique direito em **Dependências** de **`MarketFlowApp.Verificacoes`** → **Adicionar Referência de Projeto...** → marque **`MarketFlowApp`** → **OK**.
5. Confirme que **`MarketFlowApp`** continua em negrito como **Projeto de Inicialização** padrão.
6. Crie uma pasta **`Fakes`** dentro de `MarketFlowApp.Verificacoes`.

---

## 3. Código Completo dos 3 Repositórios Fake (`Fakes/`) — Polimorfismo na Prática!

### Arquivo 1: `Fakes/FakeUsuarioRepository.cs`
```csharp
using MarketFlowApp.Models;
using MarketFlowApp.Repositories;

namespace MarketFlowApp.Verificacoes.Fakes;

internal sealed class FakeUsuarioRepository : IUsuarioRepository
{
    private readonly Dictionary<string, Usuario> _usuarios = new(StringComparer.Ordinal);

    public Task<bool> ExistemUsuariosAsync() => Task.FromResult(_usuarios.Count > 0);

    public Task<Usuario?> BuscarAsync(string username) =>
        Task.FromResult(_usuarios.GetValueOrDefault(username));

    public Task CriarAsync(Usuario usuario)
    {
        var persistido = new Usuario(_usuarios.Count + 1, usuario.Username, usuario.SenhaHash, usuario.Perfil);
        _usuarios.Add(usuario.Username, persistido);
        return Task.CompletedTask;
    }

    public async Task<int?> TentarCriarPrimeiroAdministradorAsync(Usuario usuario)
    {
        if (_usuarios.Count > 0)
            return null;
        await CriarAsync(usuario);
        return _usuarios[usuario.Username].Id;
    }

    public Task AtualizarHashAsync(Usuario usuario)
    {
        _usuarios[usuario.Username].AtualizarHash(usuario.SenhaHash);
        return Task.CompletedTask;
    }
}
```

### Arquivo 2: `Fakes/FakeProdutoRepository.cs`
```csharp
using MarketFlowApp.Models;
using MarketFlowApp.Repositories;

namespace MarketFlowApp.Verificacoes.Fakes;

internal sealed class FakeProdutoRepository : IProdutoRepository
{
    private readonly Dictionary<int, Produto> _produtos = new();

    public Task<IReadOnlyList<Produto>> ListarAsync(string busca) => Task.FromResult<IReadOnlyList<Produto>>(
        _produtos.Values.Where(produto => produto.Nome.Contains(busca, StringComparison.OrdinalIgnoreCase)
            || produto.Codigo.Contains(busca, StringComparison.OrdinalIgnoreCase)).OrderBy(produto => produto.Nome).Take(200).ToArray());

    public Task<Produto?> BuscarCodigoAsync(string codigo) =>
        Task.FromResult(_produtos.Values.SingleOrDefault(produto => produto.Codigo == codigo));

    public Task SalvarAsync(Produto produto)
    {
        if (_produtos.Values.Any(atual => atual.Id != produto.Id && atual.Codigo == produto.Codigo))
            throw new InvalidOperationException("Código duplicado.");

        if (produto.EhNovo)
        {
            int id = _produtos.Count + 1;
            _produtos.Add(id, new Produto(id, produto.Codigo, produto.Nome, produto.Preco));
        }
        else
            ObterAtivo(produto.Id).AtualizarCadastro(produto.Codigo, produto.Nome, produto.Preco);
        return Task.CompletedTask;
    }

    public Task InativarAsync(int id)
    {
        ObterAtivo(id).Inativar();
        return Task.CompletedTask;
    }

    public Task ReporEstoqueAsync(int id, int quantidade, int usuarioId)
    {
        ObterAtivo(id).ReporEstoque(quantidade);
        return Task.CompletedTask;
    }

    private Produto ObterAtivo(int id) => _produtos.GetValueOrDefault(id) is { Ativo: true } produto
        ? produto
        : throw new InvalidOperationException("Produto inexistente ou inativo.");
}
```

### Arquivo 3: `Fakes/FakeVendaRepository.cs`
```csharp
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Models.Pagamentos;
using MarketFlowApp.Repositories;

namespace MarketFlowApp.Verificacoes.Fakes;

internal sealed class FakeVendaRepository : IVendaRepository
{
    private readonly Dictionary<Guid, VendaConfirmadaDto> _confirmadas = new();
    public IReadOnlyList<PedidoItemDto> UltimosItens { get; private set; } = Array.Empty<PedidoItemDto>();
    public (DateTime Inicio, DateTime Fim) UltimoPeriodo { get; private set; }

    public Task<VendaConfirmadaDto> FinalizarVendaAsync(Guid operacao, int usuarioId,
        IReadOnlyList<PedidoItemDto> itens, IFormaPagamento formaPagamento, decimal recebido)
    {
        if (_confirmadas.TryGetValue(operacao, out var existente))
            return Task.FromResult(existente);

        UltimosItens = itens.ToArray();
        const decimal totalSimulado = 10m;
        formaPagamento.ValidarPagamento(totalSimulado, recebido);
        var confirmada = new VendaConfirmadaDto(_confirmadas.Count + 1, totalSimulado, recebido, formaPagamento.Codigo);
        _confirmadas.Add(operacao, confirmada);
        return Task.FromResult(confirmada);
    }

    public Task<IReadOnlyList<ResumoVendaDto>> RelatorioAsync(DateTime inicioUtc, DateTime fimExclusivoUtc)
    {
        UltimoPeriodo = (inicioUtc, fimExclusivoUtc);
        return Task.FromResult<IReadOnlyList<ResumoVendaDto>>(Array.Empty<ResumoVendaDto>());
    }
}
```

---

## 4. Código Completo de `VerificacaoMariaDb.cs` e `Program.cs` (`A25.02`)

### Arquivo 4: `VerificacaoMariaDb.cs` (na raiz de `MarketFlowApp.Verificacoes`)
Executa os testes reais contra um banco MariaDB/MySQL descartável apenas quando você passa `--integracao` na linha de comando (as verificações padrão rodam 100% offline sem precisar de banco!):

```csharp
using MarketFlowApp.Infrastructure;
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Models.Pagamentos;
using MarketFlowApp.Repositories;
using MarketFlowApp.Services;
using MySqlConnector;

namespace MarketFlowApp.Verificacoes;

/// <summary>Exercita os repositórios com o banco real para verificar transações e concorrência.</summary>
internal static class VerificacaoMariaDb
{
    public static async Task ExecutarAsync(bool testarRollbackVenda)
    {
        string? configuracao = Environment.GetEnvironmentVariable("MARKETFLOW_DB");
        if (string.IsNullOrWhiteSpace(configuracao))
            throw new InvalidOperationException("Defina MARKETFLOW_DB para o banco descartável de integração.");

        using var banco = BancoDados.Criar();
        await BancoDados.TestarConexaoAsync(banco);
        await using var consulta = banco.CreateCommand("SELECT COUNT(*) FROM usuario");
        if (Convert.ToInt64(await consulta.ExecuteScalarAsync()) != 0)
            throw new InvalidOperationException("Use um banco de laboratório recém-criado, com a tabela usuario vazia.");

        var usuarios = new UsuarioRepository(banco);
        var produtos = new ProdutoRepository(banco);
        var vendas = new VendaRepository(banco);
        var autenticacao = new AutenticacaoService(usuarios);
        var produtoService = new ProdutoService(produtos);
        var vendaService = new VendaService(vendas, produtos);
        string senha = Guid.NewGuid().ToString("N");

        Checar(await autenticacao.PrimeiroAcessoAsync(), "Detecta tabela vazia no primeiro acesso");
        var primeiros = await Task.WhenAll(
            autenticacao.PrepararAdministradorAsync("verify.adm1", senha),
            autenticacao.PrepararAdministradorAsync("verify.adm2", senha));
        Checar(primeiros.Count(primeiro => primeiro is not null) == 1, "Somente um administrador inicial em concorrência");
        var admin = primeiros.OfType<SessaoUsuario>().Single();
        Checar(!await autenticacao.PrimeiroAcessoAsync() && await EntrarAsync(autenticacao, admin.Username, senha) == admin,
            "Sessão inicial usa o ID persistido e permite login posterior");
        await autenticacao.CriarAsync(admin, "verify.caixa", senha, PerfilUsuario.Caixa);
        await autenticacao.CriarAsync(admin, "verify.caixa2", senha, PerfilUsuario.Caixa);
        var caixa = await EntrarAsync(autenticacao, "verify.caixa", senha);
        var caixa2 = await EntrarAsync(autenticacao, "verify.caixa2", senha);

        if (testarRollbackVenda)
            await VerificarRollbackVendaAsync(caixa, admin, produtos, produtoService, vendaService, banco);

        string codigo = "V-" + Guid.NewGuid().ToString("N")[..10];
        await produtoService.SalvarAsync(admin, 0, codigo, "Café de integração", 10m);
        var produto = (await produtoService.ListarAsync(admin, "CAFÉ")).Single(p => p.Codigo == codigo);
        await produtoService.SalvarAsync(admin, produto.Id, codigo, produto.Nome, produto.Preco);
        Checar(await BuscarAsync(produtos, codigo) is { Estoque: 0, Ativo: true }, "Cadastro e edição sem alteração");

        await Task.WhenAll(produtoService.ReporEstoqueAsync(admin, produto.Id, 1),
            produtoService.ReporEstoqueAsync(admin, produto.Id, 1));
        await EsperarErroMySqlAsync(1452, () => produtos.ReporEstoqueAsync(produto.Id, 1, int.MaxValue));
        Checar((await BuscarAsync(produtos, codigo)).Estoque == 2, "Reposições simultâneas e rollback por FK");

        var itens = new[] { new ItemCarrinho(await BuscarAsync(produtos, codigo), 1) };
        Guid operacao = Guid.NewGuid();
        var dinheiro = new PagamentoDinheiro();
        DateTime inicio = DateTime.UtcNow.AddMinutes(-1);
        var confirmacoes = await Task.WhenAll(
            vendaService.FinalizarVendaAsync(caixa, operacao, itens, dinheiro, 15m),
            vendaService.FinalizarVendaAsync(caixa, operacao, itens, dinheiro, 15m));
        Checar(confirmacoes[0] == confirmacoes[1] && confirmacoes[0].Troco == 5m
            && (await BuscarAsync(produtos, codigo)).Estoque == 1, "Idempotência concorrente");

        var pix = new PagamentoPixSimulado();
        var ultimas = await Task.WhenAll(
            TentarVenderAsync(vendaService, caixa, itens, pix),
            TentarVenderAsync(vendaService, caixa2, itens, pix));
        Checar(ultimas.Count(venda => venda is not null) == 1
            && (await BuscarAsync(produtos, codigo)).Estoque == 0, "Concorrência pela última unidade");

        var relatorio = await vendaService.RelatorioAsync(admin, inicio, DateTime.UtcNow.AddMinutes(1));
        Checar(relatorio.Count == 2 && relatorio.Sum(venda => venda.Total) == 20m
            && relatorio.All(venda => venda.CriadoEmUtc.Kind == DateTimeKind.Utc), "Relatório UTC e faturamento");
        var primeiraVenda = relatorio.Single(venda => venda.Id == confirmacoes[0].Id);
        var fronteira = await vendaService.RelatorioAsync(admin, inicio, primeiraVenda.CriadoEmUtc);
        Checar(fronteira.All(venda => venda.Id != primeiraVenda.Id), "Fim exclusivo do relatório");

        await produtoService.SalvarAsync(admin, produto.Id, codigo, "Nome atualizado", 20m);
        await produtoService.InativarAsync(admin, produto.Id);
        Checar(!(await BuscarAsync(produtos, codigo)).Ativo, "Inativação lógica");

        await using var conexao = await banco.OpenConnectionAsync();
        await using var snapshot = new MySqlCommand("""
            SELECT COUNT(*) FROM venda_item WHERE produto_id = @produto AND nome = @nome AND preco_unitario = 10
            """, conexao);
        snapshot.Parameters.AddWithValue("produto", produto.Id);
        snapshot.Parameters.AddWithValue("nome", produto.Nome);
        Checar(Convert.ToInt32(await snapshot.ExecuteScalarAsync()) == 2, "Snapshot histórico");

        await using var movimentos = new MySqlCommand("""
            SELECT COUNT(*), SUM(quantidade) FROM movimento_estoque WHERE produto_id = @produto
            """, conexao);
        movimentos.Parameters.AddWithValue("produto", produto.Id);
        await using var leitor = await movimentos.ExecuteReaderAsync();
        Checar(await leitor.ReadAsync() && leitor.GetInt32(0) == 4 && leitor.GetDecimal(1) == 0m, "Auditoria de estoque");
        Console.WriteLine("Integração MariaDB/MySQL aprovada.");
    }

    private static async Task VerificarRollbackVendaAsync(SessaoUsuario caixa, SessaoUsuario admin,
        ProdutoRepository produtos, ProdutoService produtoService, VendaService vendaService, MySqlDataSource banco)
    {
        const string codigo = "MF-ROLLBACK";
        await produtoService.SalvarAsync(admin, 0, codigo, "Produto do teste de rollback", 10m);
        var produto = await BuscarAsync(produtos, codigo);
        await produtoService.ReporEstoqueAsync(admin, produto.Id, 1);
        var itens = new[] { new ItemCarrinho(await BuscarAsync(produtos, codigo), 1) };
        await EsperarErroMySqlAsync(1644, () =>
            vendaService.FinalizarVendaAsync(caixa, Guid.NewGuid(), itens, new PagamentoDinheiro(), 10m));

        await using var cmd = banco.CreateCommand("""
            SELECT (SELECT COUNT(*) FROM venda), (SELECT COUNT(*) FROM venda_item),
                   (SELECT COUNT(*) FROM movimento_estoque WHERE motivo = 'Venda')
            """);
        await using var leitor = await cmd.ExecuteReaderAsync();
        Checar(await leitor.ReadAsync() && leitor.GetInt64(0) == 0 && leitor.GetInt64(1) == 0
            && leitor.GetInt64(2) == 0 && (await BuscarAsync(produtos, codigo)).Estoque == 1,
            "Rollback de venda após gravação do cabeçalho, item e baixa");
    }

    private static async Task<SessaoUsuario> EntrarAsync(AutenticacaoService autenticacao, string username, string senha) =>
        await autenticacao.EntrarAsync(username, senha) ?? throw new InvalidOperationException("Falha no login de integração.");

    private static async Task<Produto> BuscarAsync(ProdutoRepository produtos, string codigo) =>
        await produtos.BuscarCodigoAsync(codigo) ?? throw new InvalidOperationException("Produto não encontrado.");

    private static async Task<VendaConfirmadaDto?> TentarVenderAsync(VendaService vendas, SessaoUsuario caixa,
        IReadOnlyList<ItemCarrinho> itens, IFormaPagamento pagamento)
    {
        try
        {
            return await vendas.FinalizarVendaAsync(caixa, Guid.NewGuid(), itens, pagamento, 10m);
        }
        catch (RegraVendaException)
        {
            return null;
        }
    }

    private static async Task EsperarErroMySqlAsync(int codigo, Func<Task> executar)
    {
        try
        {
            await executar();
        }
        catch (MySqlException ex) when (ex.Number == codigo)
        {
            return;
        }
        throw new InvalidOperationException($"Esperava o erro MySQL {codigo}.");
    }

    private static void Checar(bool condicao, string caso)
    {
        if (!condicao)
            throw new InvalidOperationException($"Integração falhou: {caso}.");
        Console.WriteLine($"OK — {caso}");
    }
}
```

### Arquivo 5: `Program.cs` (Suíte Offline com Fakes e Construtores dos 6 Formulários)

```csharp
using MarketFlowApp.Infrastructure;
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Models.Pagamentos;
using MarketFlowApp.Services;
using MarketFlowApp.Verificacoes;
using MarketFlowApp.Verificacoes.Fakes;
using MarketFlowApp.Views;

if (args.Contains("--integracao"))
{
    await VerificacaoMariaDb.ExecutarAsync(args.Contains("--rollback-venda"));
    return;
}

var casos = new (string Nome, Func<Task> Executar)[]
{
    ("Produto valida preço, código e nome", ValidarProduto),
    ("Edição inválida preserva o cadastro", ValidarEdicao),
    ("Estoque e produto ativo", ValidarEstoque),
    ("Carrinho agrupa, protege a lista e conserva o estado após recusa", ValidarCarrinho),
    ("Polimorfismo de pagamento", ValidarPagamento),
    ("Venda preserva o snapshot e a composição", ValidarVenda),
    ("Autenticação, salt e primeiro administrador", ValidarAutenticacao),
    ("Autorização e operações de produtos", ValidarServicos),
    ("Pedido, idempotência e relatório com fakes", ValidarPedidoERelatorio),
    ("Configuração local, precedência e diagnóstico", ValidarConfiguracao)
};

foreach (var (nome, executar) in casos)
{
    await executar();
    Console.WriteLine($"OK — {nome}");
}

ValidarConstrutoresDosFormularios();
Console.WriteLine($"OK — seis formulários construídos. {casos.Length + 1} verificações aprovadas.");

static Task ValidarProduto()
{
    var novo = new Produto(0, " 0001 ", " Arroz ", 0.01m);
    Afirmar(novo.EhNovo && novo.Codigo == "0001" && novo.Nome == "Arroz", "Normalização e identidade");
    _ = new Produto(3, new string('X', 30), new string('a', 120), Produto.PrecoMaximo);

    return RejeitarEntradasAsync(new Action[]
    {
        () => _ = new Produto(0, "", "Arroz", 1m),
        () => _ = new Produto(0, new string('x', 31), "Arroz", 1m),
        () => _ = new Produto(0, "X", "A", 1m),
        () => _ = new Produto(0, "X", new string('n', 121), 1m),
        () => _ = new Produto(0, "X", "Arroz", 0m),
        () => _ = new Produto(0, "X", "Arroz", 1.001m),
        () => _ = new Produto(0, "X", "Arroz", Produto.PrecoMaximo + 0.01m),
        () => _ = new Produto(0, "X", "Arroz", 1m, -1)
    });
}

static async Task ValidarEdicao()
{
    var produto = new Produto(1, "A", "Arroz", 2m);
    await RejeitarAsync<ArgumentException>(() => produto.AtualizarCadastro("B", "Feijão", 1.001m));
    Afirmar(produto.Codigo == "A" && produto.Nome == "Arroz" && produto.Preco == 2m, "Edição parcial");
}

static async Task ValidarEstoque()
{
    var produto = new Produto(1, "A", "Arroz", 2m, 1);
    await RejeitarAsync<ArgumentOutOfRangeException>(() => produto.ReporEstoque(0));
    await RejeitarAsync<InvalidOperationException>(() => produto.BaixarEstoque(2));
    produto.ReporEstoque(2);
    produto.BaixarEstoque(3);
    produto.Inativar();
    await RejeitarAsync<InvalidOperationException>(() => produto.ReporEstoque(1));
    produto.Ativar();
    produto.ReporEstoque(int.MaxValue);
    await RejeitarAsync<InvalidOperationException>(() => produto.ReporEstoque(1));
    Afirmar(produto.Estoque == int.MaxValue && produto.Ativo, "Limite de estoque");
}

static async Task ValidarCarrinho()
{
    var produto = new Produto(1, "A", "Arroz", 2m, 3);
    var carrinho = new Carrinho();
    carrinho.Adicionar(produto, 1);
    carrinho.Adicionar(produto, 2);
    await RejeitarAsync<InvalidOperationException>(() => carrinho.Adicionar(produto, 1));
    Afirmar(carrinho.Itens.Single().Quantidade == 3 && carrinho.Total == 6m && produto.Estoque == 3, "Agrupamento");
    var lista = (IList<ItemCarrinho>)carrinho.Itens;
    await RejeitarAsync<NotSupportedException>(lista.Clear);
    carrinho.Remover(1);
    carrinho.Adicionar(produto, 1);
    carrinho.Limpar();
    Afirmar(carrinho.Itens.Count == 0 && carrinho.Total == 0, "Limpeza");
}

static async Task ValidarPagamento()
{
    IFormaPagamento dinheiro = new PagamentoDinheiro();
    IFormaPagamento pix = new PagamentoPixSimulado();
    Afirmar(dinheiro.CalcularTroco(10m, 15m) == 5m && pix.CalcularTroco(10m, 10m) == 0m, "Troco");
    await RejeitarAsync<ArgumentException>(() => dinheiro.ValidarPagamento(10m, 9.99m));
    await RejeitarAsync<ArgumentException>(() => dinheiro.ValidarPagamento(10m, 10.001m));
    await RejeitarAsync<ArgumentException>(() => pix.ValidarPagamento(10m, 11m));
}

static async Task ValidarVenda()
{
    var produto = new Produto(1, "A", "Arroz", 2m, 2);
    var item = new ItemVenda(produto, 1);
    var itens = new List<ItemVenda> { item };
    var venda = new Venda(Guid.NewGuid(), 1, itens, new PagamentoDinheiro(), 5m);
    produto.AtualizarCadastro("A", "Feijão", 3m);
    itens.Clear();
    Afirmar(venda.Itens.Single().Nome == "Arroz" && venda.Total == 2m, "Snapshot e cópia da coleção");
    await RejeitarAsync<ArgumentException>(() =>
        _ = new Venda(Guid.NewGuid(), 1, new[] { item, item }, new PagamentoDinheiro(), 5m));
}

static async Task ValidarAutenticacao()
{
    var fake = new FakeUsuarioRepository();
    var autenticacao = new AutenticacaoService(fake);
    const string senha = "A1b2c3";
    Afirmar(await autenticacao.PrimeiroAcessoAsync(), "Banco vazio oferece o primeiro acesso");
    await RejeitarTarefaAsync<ArgumentException>(() => autenticacao.PrepararAdministradorAsync("prof", "curta"));
    var preparada = await autenticacao.PrepararAdministradorAsync(" PROF ", senha);
    Afirmar(preparada is { Id: > 0, Username: "prof", Perfil: PerfilUsuario.Administrador },
        "Cadastro inicial devolve a sessão com ID persistido");
    Afirmar(!await autenticacao.PrimeiroAcessoAsync(), "Conta existente volta ao login normal");
    Afirmar(await autenticacao.PrepararAdministradorAsync("outro", senha) is null,
        "Cadastro simultâneo não cria outro administrador");
    Afirmar(await autenticacao.EntrarAsync("prof", "senha incorreta") is null, "Rejeição de senha");
    var admin = await autenticacao.EntrarAsync("Prof", senha) ?? throw new Exception("Administrador ausente.");
    Afirmar(admin == preparada, "Sessão inicial corresponde ao login posterior");
    await RejeitarTarefaAsync<ArgumentException>(() => autenticacao.CriarAsync(admin, "caixa", "curta", PerfilUsuario.Caixa));
    await autenticacao.CriarAsync(admin, "caixa", senha, PerfilUsuario.Caixa);
    var credencialAdmin = await fake.BuscarAsync("prof");
    var credencialCaixa = await fake.BuscarAsync("caixa");
    Afirmar(admin.Perfil == PerfilUsuario.Administrador && credencialAdmin is not null && credencialCaixa is not null
        && credencialAdmin.SenhaHash != credencialCaixa.SenhaHash && credencialAdmin.SenhaHash != senha, "Hash e salt");
    var operador = await autenticacao.EntrarAsync("caixa", senha);
    Afirmar(operador?.Perfil == PerfilUsuario.Caixa, "Perfil de caixa");
}

static async Task ValidarServicos()
{
    var admin = new SessaoUsuario(1, "adm", PerfilUsuario.Administrador);
    var caixa = new SessaoUsuario(2, "caixa", PerfilUsuario.Caixa);
    var produtos = new FakeProdutoRepository();
    var servico = new ProdutoService(produtos);
    await RejeitarTarefaAsync<UnauthorizedAccessException>(() => servico.ListarAsync(caixa, ""));
    await RejeitarTarefaAsync<ArgumentException>(() => servico.SalvarAsync(admin, 0, "A", "Alface", 0m));
    await servico.SalvarAsync(admin, 0, "A", "Alface", 4m);
    var produto = (await servico.ListarAsync(admin, " ALF ")).Single();
    await servico.ReporEstoqueAsync(admin, produto.Id, 3);
    await servico.SalvarAsync(admin, produto.Id, "A", "Alface", 5m);
    await servico.InativarAsync(admin, produto.Id);
    Afirmar(produto.Estoque == 3 && produto.Preco == 5m && !produto.Ativo, "CRUD e inativação");
    await RejeitarTarefaAsync<InvalidOperationException>(() => servico.ReporEstoqueAsync(admin, produto.Id, 1));
}

static async Task ValidarPedidoERelatorio()
{
    var admin = new SessaoUsuario(1, "adm", PerfilUsuario.Administrador);
    var caixa = new SessaoUsuario(2, "caixa", PerfilUsuario.Caixa);
    var fake = new FakeVendaRepository();
    var vendas = new VendaService(fake, new FakeProdutoRepository());
    var itens = new[] { new ItemCarrinho(new Produto(7, "A", "Arroz", 1m, 2), 2) };
    var dinheiro = new PagamentoDinheiro();
    Guid operacao = Guid.NewGuid();
    await RejeitarTarefaAsync<UnauthorizedAccessException>(() => vendas.FinalizarVendaAsync(admin, operacao, itens, dinheiro, 15m));
    await RejeitarTarefaAsync<RegraVendaException>(() => vendas.FinalizarVendaAsync(caixa, Guid.Empty, itens, dinheiro, 15m));
    var primeira = await vendas.FinalizarVendaAsync(caixa, operacao, itens, dinheiro, 15m);
    var segunda = await vendas.FinalizarVendaAsync(caixa, operacao, itens, dinheiro, 15m);
    Afirmar(primeira == segunda && primeira.Troco == 5m && fake.UltimosItens.Single() == new PedidoItemDto(7, 2), "Pedido");

    var inicio = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    var fim = inicio.AddDays(1);
    await RejeitarTarefaAsync<UnauthorizedAccessException>(() => vendas.RelatorioAsync(caixa, inicio, fim));
    await RejeitarTarefaAsync<ArgumentException>(() => vendas.RelatorioAsync(admin, inicio, inicio));
    await vendas.RelatorioAsync(admin, inicio, fim);
    Afirmar(fake.UltimoPeriodo == (inicio, fim), "Intervalo UTC");
}

static async Task ValidarConfiguracao()
{
    var pasta = Directory.CreateTempSubdirectory("marketflow-config-");
    try
    {
        await RejeitarAsync<InvalidOperationException>(() => _ = ConfiguracaoBanco.Ler(pasta.FullName, null));
        await File.WriteAllTextAsync(Path.Combine(pasta.FullName, "appsettings.local.json"),
            """{"ConnectionStrings":{"MarketFlow":"Server=localhost;Port=3307"}}""");
        string arquivo = ConfiguracaoBanco.Ler(pasta.FullName, null);
        string variavel = ConfiguracaoBanco.Ler(pasta.FullName, "Server=127.0.0.1;Port=3308");
        Afirmar(arquivo.Contains("3307") && variavel.Contains("3308") && variavel.Contains("Utc"), "Precedência e UTC");
        await RejeitarAsync<InvalidOperationException>(() => _ = ConfiguracaoBanco.Ler(pasta.FullName, "Port=invalida"));
    }
    finally
    {
        File.Delete(Path.Combine(pasta.FullName, "appsettings.local.json"));
        pasta.Delete();
    }
}

static void ValidarConstrutoresDosFormularios()
{
    Exception? falha = null;
    var thread = new Thread(() =>
    {
        try
        {
            using var login = new FormLogin();
            using var menu = new FormMenuAdmin();
            using var produtos = new FormProdutos();
            using var caixa = new FormCaixa();
            using var relatorio = new FormRelatorioVendas();
            using var usuarios = new FormUsuarios();
            Afirmar(login.AcceptButton is not null && caixa.Controls.ContainsKey("pnlEdicao"), "Controles do Designer");
        }
        catch (Exception ex)
        {
            falha = ex;
        }
    });
    thread.SetApartmentState(ApartmentState.STA);
    thread.Start();
    thread.Join();
    if (falha is not null)
        throw new InvalidOperationException("Falha ao construir formulários.", falha);
}

static async Task RejeitarEntradasAsync(IEnumerable<Action> acoes)
{
    foreach (var acao in acoes)
        await RejeitarAsync<ArgumentException>(acao);
}

static Task RejeitarAsync<T>(Action acao) where T : Exception => RejeitarTarefaAsync<T>(() =>
{
    acao();
    return Task.CompletedTask;
});

static async Task RejeitarTarefaAsync<T>(Func<Task> acao) where T : Exception
{
    try
    {
        await acao();
    }
    catch (T)
    {
        return;
    }
    throw new InvalidOperationException($"Era esperada uma exceção {typeof(T).Name}.");
}

static void Afirmar(bool condicao, string descricao)
{
    if (!condicao)
        throw new InvalidOperationException($"Verificação falhou: {descricao}.");
}
```

### Executando e Fazendo a Prova de Regressão (`A25.02`)

Com os 3 Fakes, `VerificacaoMariaDb.cs` e `Program.cs` criados no projeto `MarketFlowApp.Verificacoes`, as verificações padrão rodam 100% em memória sem credenciais de banco:
1. No Terminal do VS 2022 (`Ctrl+'`), execute:
   ```powershell
   dotnet build MarketFlow.sln -c Release
   dotnet run --project tests/MarketFlowApp.Verificacoes -c Release
   ```
   Saída esperada: **`OK — seis formulários construídos. 11 verificações aprovadas.`**
2. **Prova de regressão obrigatória:** altere temporariamente `if (preco <= 0 ...)` em `Models/Produto.cs` para `if (preco < 0 ...)`, rode a suíte e comprove que `"Produto valida preço, código e nome"` **falha detectando o defeito**. Restaure `<= 0` e confirme todas as 11 aprovações!
3. *(Opcional com banco descartável vazio e `MARKETFLOW_DB` apontando para ele)*: execute `dotnet run --project tests/MarketFlowApp.Verificacoes -c Release -- --integracao` para validar concorrência, idempotência e rollback de reposição no MariaDB/MySQL. Para o rollback de venda após escrita, use `--integracao --rollback-venda` com o gatilho e uma base nova seguindo a [validação manual](VALIDACAO-MANUAL.md#rollback-de-venda-após-escrita).

---

## 5. Roteiro Manual em Dupla e Publicação Autocontida pelo Visual Studio 2022 (`A25.03`–`A25.06`)

1. **Roteiro manual (`A25.03`):** execute todos os casos de [VALIDACAO-MANUAL.md](VALIDACAO-MANUAL.md) em dupla invertendo os papéis de Administrador e Caixa.
2. **Publicar pelo VS 2022 (`A25.04`):**
   - Clique direito em **`MarketFlowApp`** → **Publicar...** → **Pasta** (`artifacts\publish`) → **Concluir**.
   - Clique em **Mostrar todas as configurações** e selecione:
     - **Configuração:** `Release`
     - **Estrutura de destino:** `net8.0-windows`
     - **Modo de implantação:** **`Autocontido`** (*Self-contained*)
     - **Runtime de destino:** **`win-x64`**
     - Deixe *Produzir arquivo único* e *Cortar código não usado (Trimming)* desmarcados → **Salvar** → **Publicar**.
   - *(Equivalente no terminal: `dotnet publish src/MarketFlowApp -c Release -r win-x64 --self-contained true -o artifacts/publish`.)*
3. **Executar fora do VS 2022 (`A25.05`):**
   - Feche o Visual Studio 2022.
   - Confira que a pasta `artifacts\publish` contém **`appsettings.example.json`** e **NÃO** contém sua senha (`appsettings.local.json` foi excluído pelo `CopyToPublishDirectory="Never"`!).
   - Copie a pasta inteira para o ambiente de teste, crie **`appsettings.local.json`** ao lado de **`MarketFlowApp.exe`** (ou defina `MARKETFLOW_DB`) e abra `MarketFlowApp.exe` demonstrando login por perfil, consulta/reposição, venda simulada (Dinheiro e PIX) e relatório!
4. **Entrega final (`A25.06`):** código-fonte sem `bin`/`obj`/`.vs`/`appsettings.local.json`, scripts SQL, evidências por ID no [Caderno de Evidências](CADERNO-DE-EVIDENCIAS.md) e registro explícito dos limites (pagamentos simulados, recibo sem valor fiscal, conexão desktop didática e tentativa pendente volátil na RAM).

Registre todas as evidências da [Aula 25 no Caderno de Atividades](ATIVIDADES-POR-CONCEITO.md#aula-25) no [Caderno de Evidências](CADERNO-DE-EVIDENCIAS.md).

[Anterior: Aula 24 — Cadastro de usuários](24-Cadastro-de-Usuarios.md) · [Índice Geral](README.md)
