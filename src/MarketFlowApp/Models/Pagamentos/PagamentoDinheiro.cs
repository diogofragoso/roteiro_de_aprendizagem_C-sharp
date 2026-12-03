namespace MarketFlowApp.Models.Pagamentos;

public sealed class PagamentoDinheiro : IFormaPagamento
{
    public string Codigo => "Dinheiro";
    public string NomeExibicao => "Dinheiro";

    public void ValidarPagamento(decimal totalVenda, decimal valorInformado)
    {
        if (totalVenda <= 0 || totalVenda > Venda.ValorMaximo || valorInformado < totalVenda
            || valorInformado > Venda.ValorMaximo || decimal.Round(valorInformado, 2) != valorInformado)
            throw new ArgumentException($"Informe um valor em dinheiro válido para o total de {totalVenda:C}.");
    }

    public decimal CalcularTroco(decimal totalVenda, decimal valorInformado)
    {
        ValidarPagamento(totalVenda, valorInformado);
        return valorInformado - totalVenda;
    }
}
