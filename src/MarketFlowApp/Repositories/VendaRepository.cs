using MarketFlowApp.Infrastructure;
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Models.Pagamentos;
using MySqlConnector;

namespace MarketFlowApp.Repositories;

/// <summary>Confirma vendas e baixas de estoque em uma transação e consulta o histórico por período.</summary>
public sealed class VendaRepository : IVendaRepository
{
    private readonly MySqlDataSource _banco;

    public VendaRepository(MySqlDataSource banco) => _banco = banco;

    public async Task<VendaConfirmadaDto> FinalizarVendaAsync(Guid operacao, int usuarioId,
        IReadOnlyList<PedidoItemDto> itens, IFormaPagamento formaPagamento, decimal recebido)
    {
        // Duas tentativas com o mesmo Guid aguardam o mesmo bloqueio nomeado.
        string chave = $"marketflow:venda:{operacao:D}";
        await using var conexao = await _banco.OpenConnectionAsync();
        await BloqueioNomeado.AdquirirAsync(conexao, chave);
        try
        {
            await using var transacao = await conexao.BeginTransactionAsync();
            // Se uma tentativa anterior já gravou a venda, devolve a confirmação existente sem baixar estoque de novo.
            var confirmada = await BuscarOperacaoAsync(conexao, transacao, operacao, usuarioId);
            if (confirmada is not null)
                return confirmada;

            // Lê preço e saldo atuais. O FOR UPDATE bloqueia cada produto até o fim da transação.
            // A ordem por ID reduz o risco de impasse quando vendas diferentes têm produtos em comum.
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

            // Grava o cabeçalho, os dados históricos dos itens, a baixa e seus movimentos na mesma transação.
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
            // O commit confirma o conjunto. Uma falha antes dele desfaz as alterações ao descartar a transação.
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
        // Confere se a confirmação encontrada pertence ao mesmo operador.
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

    // Usa um limite final exclusivo para que períodos adjacentes não contem a mesma venda duas vezes.
    public async Task<IReadOnlyList<ResumoVendaDto>> RelatorioAsync(DateTime inicioUtc, DateTime fimExclusivoUtc)
    {
        await using var conexao = await _banco.OpenConnectionAsync();
        await using var cmd = conexao.CreateCommand();
        cmd.CommandText = """
            SELECT v.id, v.criado_em, u.username, v.forma_pagamento, v.total
            FROM venda v JOIN usuario u ON u.id = v.usuario_id
            WHERE v.criado_em >= @inicio AND v.criado_em < @fim
            ORDER BY v.criado_em, v.id
            """;
        cmd.Parameters.AddWithValue("inicio", inicioUtc);
        cmd.Parameters.AddWithValue("fim", fimExclusivoUtc);
        var resultado = new List<ResumoVendaDto>();
        await using var leitor = await cmd.ExecuteReaderAsync();
        while (await leitor.ReadAsync())
            resultado.Add(new ResumoVendaDto(leitor.GetInt32(0), leitor.GetDateTime(1), leitor.GetString(2),
                leitor.GetString(3), leitor.GetDecimal(4)));
        return resultado;
    }
}
