namespace MarketFlowApp.Models.Dtos;

/// <summary>Transporta o ID e a quantidade solicitada. O repositório consulta o preço e o estoque atuais.</summary>
public sealed record PedidoItemDto(int ProdutoId, int Quantidade);
