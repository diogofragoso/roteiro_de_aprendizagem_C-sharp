namespace MarketFlowApp.Models.Pagamentos;

public sealed class PagamentoPixSimulado : IFormaPagamento
{
    public string Codigo => "PixSimulado";
    public string NomeExibicao => "PIX simulado";

    public void ValidarPagamento(decimal totalVenda, decimal valorInformado)
    {
        if (totalVenda <= 0 || totalVenda > Venda.ValorMaximo || valorInformado != totalVenda
            || decimal.Round(valorInformado, 2) != valorInformado)
            throw new ArgumentException($"Informe exatamente {totalVenda:C} para o PIX simulado.");
    }

    public decimal CalcularTroco(decimal totalVenda, decimal valorInformado)
    {
        ValidarPagamento(totalVenda, valorInformado);
        return 0;
    }
}
