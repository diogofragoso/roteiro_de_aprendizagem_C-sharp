using MarketFlowApp.Infrastructure;
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Models.Pagamentos;
using MarketFlowApp.Services;
using MarketFlowApp.Verificacoes;
using MarketFlowApp.Verificacoes.Fakes;
using MarketFlowApp.Views;

// Com --integracao, executa os cenários que exigem um MariaDB/MySQL de laboratório.
if (args.Contains("--integracao"))
{
    await VerificacaoMariaDb.ExecutarAsync(args.Contains("--rollback-venda"));
    return;
}

// Cada entrada associa o nome do cenário ao método executado na suíte sem banco.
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

// Confere o agrupamento, o limite de estoque e a proteção da coleção exposta à tela.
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

// Altera o produto e a coleção originais para conferir se a venda conserva os dados já confirmados.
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

// Os fakes permitem inspecionar o pedido e o período repassados pelo serviço.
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

// Os formulários são construídos em uma thread STA, como no aplicativo WinForms.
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

// Um cenário de rejeição passa quando a ação lança a exceção esperada.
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
