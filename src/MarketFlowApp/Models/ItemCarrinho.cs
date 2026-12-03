namespace MarketFlowApp.Models;

public sealed class ItemCarrinho
{
    public ItemCarrinho(Produto produto, int quantidade)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(produto.Id);
        produto.GarantirDisponibilidade(quantidade);
        ProdutoId = produto.Id;
        Codigo = produto.Codigo;
        Nome = produto.Nome;
        Preco = produto.Preco;
        Quantidade = quantidade;
    }

    public int ProdutoId { get; private set; }
    public string Codigo { get; private set; }
    public string Nome { get; private set; }
    public decimal Preco { get; private set; }
    public int Quantidade { get; private set; }
    public decimal Subtotal => Preco * Quantidade;
}
