namespace MarketFlowApp.Models.Dtos;

public sealed record VendaConfirmadaDto(int Id, decimal Total, decimal Recebido, string FormaPagamento)
{
    public decimal Troco => Recebido - Total;
}
