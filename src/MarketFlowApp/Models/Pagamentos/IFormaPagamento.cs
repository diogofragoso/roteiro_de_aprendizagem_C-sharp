namespace MarketFlowApp.Models.Pagamentos;

/// <summary>Define o contrato de pagamento que a venda e o caixa usam por polimorfismo.</summary>
public interface IFormaPagamento
{
    // O código vai para o banco e o nome de exibição aparece na interface.
    string Codigo { get; }
    string NomeExibicao { get; }
    void ValidarPagamento(decimal totalVenda, decimal valorInformado);
    decimal CalcularTroco(decimal totalVenda, decimal valorInformado);
}
