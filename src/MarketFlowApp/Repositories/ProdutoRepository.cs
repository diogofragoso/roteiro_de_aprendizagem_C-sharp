using MarketFlowApp.Models;
using MySqlConnector;

namespace MarketFlowApp.Repositories;

public sealed class ProdutoRepository : IProdutoRepository
{
    private readonly MySqlDataSource _banco;

    public ProdutoRepository(MySqlDataSource banco) => _banco = banco;

    internal static Produto Ler(MySqlDataReader leitor) => new(leitor.GetInt32(0), leitor.GetString(1),
        leitor.GetString(2), leitor.GetDecimal(3), leitor.GetInt32(4), leitor.GetBoolean(5));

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

    public async Task InativarAsync(int id)
    {
        await using var conexao = await _banco.OpenConnectionAsync();
        await using var cmd = conexao.CreateCommand();
        cmd.CommandText = "UPDATE produto SET ativo = 0 WHERE id = @id AND ativo = 1";
        cmd.Parameters.AddWithValue("id", id);
        if (await cmd.ExecuteNonQueryAsync() != 1)
            throw new InvalidOperationException("Produto inexistente ou já inativo.");
    }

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
}
