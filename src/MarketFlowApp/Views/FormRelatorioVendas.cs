using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;
using MarketFlowApp.Views.Helpers;

namespace MarketFlowApp.Views;

/// <summary>Consulta vendas por período e mostra a quantidade e o faturamento na tela administrativa.</summary>
public partial class FormRelatorioVendas : FormBase
{
    private readonly SessaoUsuario _sessao = null!;
    private readonly VendaService _vendas = null!;

    public FormRelatorioVendas()
    {
        InitializeComponent();
        dgvVendas.AutoGenerateColumns = false;
    }

    public FormRelatorioVendas(SessaoUsuario sessao, VendaService vendas) : this()
    {
        AutorizacaoService.ExigirAdministrador(sessao);
        _sessao = sessao;
        _vendas = vendas;
        dtpDataInicial.Value = DateTime.Today;
        dtpDataFinal.Value = DateTime.Today;
    }

    private async void btnConsultar_Click(object? sender, EventArgs e) =>
        await ExecutorSeguroUi.ExecutarAsync(this, async () =>
        {
            DateTime inicio = dtpDataInicial.Value.Date;
            DateTime fim = dtpDataFinal.Value.Date;
            if (fim < inicio)
                throw new ArgumentException("A data final deve ser igual ou posterior à data inicial.");

            // Usa a meia-noite do dia seguinte como fim exclusivo para incluir toda a data final.
            // A consulta recebe UTC e a grade apresenta o horário local.
            var vendas = await _vendas.RelatorioAsync(_sessao, inicio.ToUniversalTime(), fim.AddDays(1).ToUniversalTime());
            dgvVendas.DataSource = vendas.Select(venda => new
            {
                venda.Id,
                CriadoEmLocal = venda.CriadoEmUtc.ToLocalTime(),
                venda.Username,
                FormaPagamento = venda.FormaPagamento == "PixSimulado" ? "PIX simulado" : venda.FormaPagamento,
                venda.Total
            }).ToList();
            lblQuantidadeVendas.Text = $"Vendas: {vendas.Count}";
            lblFaturamentoTotal.Text = $"Faturamento: {vendas.Sum(venda => venda.Total):C}";
        });
}
