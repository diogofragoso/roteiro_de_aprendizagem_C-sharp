using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Models.Pagamentos;
using MarketFlowApp.Repositories;

namespace MarketFlowApp.Services;

/// <summary>Autoriza operações do caixa e consultas administrativas de vendas.</summary>
public sealed class VendaService
{
    private readonly IVendaRepository _vendas;
    private readonly IProdutoRepository _produtos;

    public VendaService(IVendaRepository vendas, IProdutoRepository produtos)
    {
        _vendas = vendas;
        _produtos = produtos;
    }

    public Task<Produto?> BuscarProdutoAsync(SessaoUsuario sessao, string codigo)
    {
        AutorizacaoService.ExigirCaixa(sessao);
        codigo = codigo.Trim();
        if (codigo.Length is < 1 or > 30)
            throw new ArgumentException("Informe um código de 1 a 30 caracteres.");
        return _produtos.BuscarCodigoAsync(codigo);
    }

    public Task<VendaConfirmadaDto> FinalizarVendaAsync(SessaoUsuario sessao, Guid operacao,
        IReadOnlyList<ItemCarrinho> itens, IFormaPagamento formaPagamento, decimal recebido)
    {
        AutorizacaoService.ExigirCaixa(sessao);
        if (operacao == Guid.Empty || itens.Count == 0 || itens.Any(item => item.Quantidade <= 0)
            || itens.Select(item => item.ProdutoId).Distinct().Count() != itens.Count)
            throw new RegraVendaException("Adicione itens válidos e agrupe os produtos repetidos antes de finalizar.");

        // Envia apenas IDs e quantidades. O repositório recalcula a venda com os preços atuais.
        var pedidos = itens.Select(item => new PedidoItemDto(item.ProdutoId, item.Quantidade)).ToArray();
        return _vendas.FinalizarVendaAsync(operacao, sessao.Id, pedidos, formaPagamento, recebido);
    }

    public Task<IReadOnlyList<ResumoVendaDto>> RelatorioAsync(SessaoUsuario sessao, DateTime inicioUtc, DateTime fimExclusivoUtc)
    {
        AutorizacaoService.ExigirAdministrador(sessao);
        // O período inclui o início e exclui o fim. A tela converte as datas para UTC antes da consulta.
        if (inicioUtc.Kind != DateTimeKind.Utc || fimExclusivoUtc.Kind != DateTimeKind.Utc || fimExclusivoUtc <= inicioUtc)
            throw new ArgumentException("Informe um intervalo UTC válido.");
        return _vendas.RelatorioAsync(inicioUtc, fimExclusivoUtc);
    }
}
