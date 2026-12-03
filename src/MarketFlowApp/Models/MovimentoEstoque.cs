namespace MarketFlowApp.Models;

public sealed class MovimentoEstoque
{
    public MovimentoEstoque(int produtoId, int usuarioId, int quantidade, string motivo)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(produtoId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(usuarioId);
        if (!(motivo == "Reposicao" && quantidade > 0 || motivo == "Venda" && quantidade < 0))
            throw new ArgumentException("A quantidade deve ser positiva na reposição e negativa na venda.");
        ProdutoId = produtoId;
        UsuarioId = usuarioId;
        Quantidade = quantidade;
        Motivo = motivo;
    }

    public int ProdutoId { get; private set; }
    public int UsuarioId { get; private set; }
    public int Quantidade { get; private set; }
    public string Motivo { get; private set; }
}
