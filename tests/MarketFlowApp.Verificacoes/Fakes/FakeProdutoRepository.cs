using MarketFlowApp.Models;
using MarketFlowApp.Repositories;

namespace MarketFlowApp.Verificacoes.Fakes;

/// <summary>Armazena produtos em memória para testar o serviço sem uma conexão MySQL.</summary>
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
