namespace MarketFlowApp.Models.Dtos;

/// <summary>Transporta os valores já gravados para a confirmação exibida no caixa.</summary>
public sealed record VendaConfirmadaDto(int Id, decimal Total, decimal Recebido, string FormaPagamento)
{
    public decimal Troco => Recebido - Total;
}
