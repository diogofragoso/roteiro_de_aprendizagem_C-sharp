namespace MarketFlowApp.Models.Pagamentos;

public interface IFormaPagamento
{
    string Codigo { get; }
    string NomeExibicao { get; }
    void ValidarPagamento(decimal totalVenda, decimal valorInformado);
    decimal CalcularTroco(decimal totalVenda, decimal valorInformado);
}
