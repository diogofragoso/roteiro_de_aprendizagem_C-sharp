using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Models.Pagamentos;
using MarketFlowApp.Repositories;

namespace MarketFlowApp.Verificacoes.Fakes;

/// <summary>Simula confirmações por Guid e registra os argumentos recebidos nas consultas.</summary>
internal sealed class FakeVendaRepository : IVendaRepository
{
    private readonly Dictionary<Guid, VendaConfirmadaDto> _confirmadas = new();
    public IReadOnlyList<PedidoItemDto> UltimosItens { get; private set; } = Array.Empty<PedidoItemDto>();
    public (DateTime Inicio, DateTime Fim) UltimoPeriodo { get; private set; }

    public Task<VendaConfirmadaDto> FinalizarVendaAsync(Guid operacao, int usuarioId,
        IReadOnlyList<PedidoItemDto> itens, IFormaPagamento formaPagamento, decimal recebido)
    {
        if (_confirmadas.TryGetValue(operacao, out var existente))
            return Task.FromResult(existente);

        UltimosItens = itens.ToArray();
        // Usa um total fixo para testar o repasse dos dados pelo serviço sem consultar preços ou estoque.
        const decimal totalSimulado = 10m;
        formaPagamento.ValidarPagamento(totalSimulado, recebido);
        var confirmada = new VendaConfirmadaDto(_confirmadas.Count + 1, totalSimulado, recebido, formaPagamento.Codigo);
        _confirmadas.Add(operacao, confirmada);
        return Task.FromResult(confirmada);
    }

    public Task<IReadOnlyList<ResumoVendaDto>> RelatorioAsync(DateTime inicioUtc, DateTime fimExclusivoUtc)
    {
        UltimoPeriodo = (inicioUtc, fimExclusivoUtc);
        return Task.FromResult<IReadOnlyList<ResumoVendaDto>>(Array.Empty<ResumoVendaDto>());
    }
}
