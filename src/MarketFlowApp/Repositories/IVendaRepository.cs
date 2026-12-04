using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Models.Pagamentos;

namespace MarketFlowApp.Repositories;

/// <summary>Define a confirmação de vendas e a leitura de dados do relatório.</summary>
public interface IVendaRepository
{
    // Repetir o mesmo Guid em uma tentativa permite recuperar uma confirmação já registrada.
    Task<VendaConfirmadaDto> FinalizarVendaAsync(Guid operacao, int usuarioId,
        IReadOnlyList<PedidoItemDto> itens, IFormaPagamento formaPagamento, decimal recebido);
    Task<IReadOnlyList<ResumoVendaDto>> RelatorioAsync(DateTime inicioUtc, DateTime fimExclusivoUtc);
}
