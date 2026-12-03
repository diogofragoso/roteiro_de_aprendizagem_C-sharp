namespace MarketFlowApp.Models.Dtos;

public sealed record ResumoVendaDto(int Id, DateTime CriadoEmUtc, string Username, string FormaPagamento, decimal Total);
