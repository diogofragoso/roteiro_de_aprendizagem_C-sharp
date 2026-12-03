using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Models.Pagamentos;

namespace MarketFlowApp.Repositories;

public interface IVendaRepository
{
    Task<VendaConfirmadaDto> FinalizarVendaAsync(Guid operacao, int usuarioId,
        IReadOnlyList<PedidoItemDto> itens, IFormaPagamento formaPagamento, decimal recebido);
    Task<IReadOnlyList<ResumoVendaDto>> RelatorioAsync(DateTime inicioUtc, DateTime fimExclusivoUtc);
}
