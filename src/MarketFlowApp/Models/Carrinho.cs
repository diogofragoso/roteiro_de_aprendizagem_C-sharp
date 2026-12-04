namespace MarketFlowApp.Models;

/// <summary>Organiza os itens de uma compra em andamento, mantida em memória no caixa.</summary>
public sealed class Carrinho
{
    private readonly List<ItemCarrinho> _itens = new();

    // A tela consulta a lista por uma coleção somente leitura. As alterações passam pelo carrinho.
    public Carrinho() => Itens = _itens.AsReadOnly();

    public IReadOnlyList<ItemCarrinho> Itens { get; }
    public decimal Total => _itens.Sum(item => item.Subtotal);

    public void Adicionar(Produto produto, int quantidade)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantidade);
        // Agrupa pelo ID do produto. Ao recriar o item, valida a disponibilidade para a quantidade acumulada.
        int indice = _itens.FindIndex(item => item.ProdutoId == produto.Id);
        if (indice < 0)
            _itens.Add(new ItemCarrinho(produto, quantidade));
        else
            _itens[indice] = new ItemCarrinho(produto, checked(_itens[indice].Quantidade + quantidade));
    }

    public void Remover(int produtoId) => _itens.RemoveAll(item => item.ProdutoId == produtoId);

    public void Limpar() => _itens.Clear();
}
