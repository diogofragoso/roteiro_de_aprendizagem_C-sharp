using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Repositories;

namespace MarketFlowApp.Services;

public sealed class ProdutoService
{
    private readonly IProdutoRepository _produtos;

    public ProdutoService(IProdutoRepository produtos) => _produtos = produtos;

    public Task<IReadOnlyList<Produto>> ListarAsync(SessaoUsuario sessao, string busca)
    {
        AutorizacaoService.ExigirAdministrador(sessao);
        return _produtos.ListarAsync(busca.Trim());
    }

    public Task SalvarAsync(SessaoUsuario sessao, int id, string codigo, string nome, decimal preco)
    {
        AutorizacaoService.ExigirAdministrador(sessao);
        return _produtos.SalvarAsync(new Produto(id, codigo, nome, preco));
    }

    public Task InativarAsync(SessaoUsuario sessao, int id)
    {
        AutorizacaoService.ExigirAdministrador(sessao);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        return _produtos.InativarAsync(id);
    }

    public Task ReporEstoqueAsync(SessaoUsuario sessao, int id, int quantidade)
    {
        AutorizacaoService.ExigirAdministrador(sessao);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantidade);
        return _produtos.ReporEstoqueAsync(id, quantidade, sessao.Id);
    }
}
