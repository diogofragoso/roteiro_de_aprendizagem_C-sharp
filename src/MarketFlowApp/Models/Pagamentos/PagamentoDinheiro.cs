namespace MarketFlowApp.Models.Pagamentos;

/// <summary>Aceita pagamento em dinheiro a partir do total da venda e calcula o troco.</summary>
public sealed class PagamentoDinheiro : IFormaPagamento
{
    public string Codigo => "Dinheiro";
    public string NomeExibicao => "Dinheiro";

    public void ValidarPagamento(decimal totalVenda, decimal valorInformado)
    {
        // Valida os limites monetários e verifica se o valor informado tem precisão de centavos.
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
