namespace MarketFlowApp.Models.Dtos;

/// <summary>Transporta os dados de uma venda usados pelo relatório. A data chega em UTC.</summary>
public sealed record ResumoVendaDto(int Id, DateTime CriadoEmUtc, string Username, string FormaPagamento, decimal Total);
