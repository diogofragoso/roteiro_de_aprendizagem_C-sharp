using MarketFlowApp.Models;

namespace MarketFlowApp.Repositories;

public interface IProdutoRepository
{
    Task<IReadOnlyList<Produto>> ListarAsync(string busca);
    Task<Produto?> BuscarCodigoAsync(string codigo);
    Task SalvarAsync(Produto produto);
    Task InativarAsync(int id);
    Task ReporEstoqueAsync(int id, int quantidade, int usuarioId);
}
