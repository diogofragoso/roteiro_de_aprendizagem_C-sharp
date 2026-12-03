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
