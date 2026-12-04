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
        // Dispara dois cadastros iniciais para verificar se o banco permite somente um administrador inicial.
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
        // Repete o mesmo Guid em chamadas concorrentes e confere se o saldo diminui uma única vez.
        var confirmacoes = await Task.WhenAll(
            vendaService.FinalizarVendaAsync(caixa, operacao, itens, dinheiro, 15m),
            vendaService.FinalizarVendaAsync(caixa, operacao, itens, dinheiro, 15m));
        Checar(confirmacoes[0] == confirmacoes[1] && confirmacoes[0].Troco == 5m
            && (await BuscarAsync(produtos, codigo)).Estoque == 1, "Idempotência concorrente");

        var pix = new PagamentoPixSimulado();
        // Duas sessões tentam comprar a última unidade em vendas distintas.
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

    // Depois da falha provocada no banco de laboratório, confere o saldo e os registros da venda.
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
