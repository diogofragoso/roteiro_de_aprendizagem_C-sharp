using MarketFlowApp.Models.Pagamentos;

namespace MarketFlowApp.Models;

public sealed class Venda : EntidadeBase
{
    public const decimal ValorMaximo = 9_999_999_999.99m;

    public Venda(Guid operacao, int usuarioId, IEnumerable<ItemVenda> itens,
        IFormaPagamento formaPagamento, decimal recebido) : base(0)
    {
        if (operacao == Guid.Empty)
            throw new ArgumentException("Identificador da operação inválido.", nameof(operacao));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(usuarioId);
        Itens = Array.AsReadOnly(itens.ToArray());
        if (Itens.Select(item => item.ProdutoId).Distinct().Count() != Itens.Count)
            throw new ArgumentException("Agrupe os produtos repetidos na venda.");

        Total = Itens.Sum(item => item.Subtotal);
        if (Total <= 0 || Total > ValorMaximo)
            throw new InvalidOperationException("O total da venda está fora dos limites.");
        formaPagamento.ValidarPagamento(Total, recebido);
        Operacao = operacao;
        UsuarioId = usuarioId;
        FormaPagamento = formaPagamento.Codigo;
        Recebido = recebido;
    }

    public Guid Operacao { get; private set; }
    public int UsuarioId { get; private set; }
    public IReadOnlyList<ItemVenda> Itens { get; }
    public string FormaPagamento { get; private set; }
    public decimal Total { get; private set; }
    public decimal Recebido { get; private set; }
}
