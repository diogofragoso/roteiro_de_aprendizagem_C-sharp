using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;
using MarketFlowApp.Views.Helpers;

namespace MarketFlowApp.Views;

/// <summary>Recebe os dados da nova conta e chama o serviço responsável pelo cadastro.</summary>
public partial class FormUsuarios : FormBase
{
    private readonly SessaoUsuario _sessao = null!;
    private readonly AutenticacaoService _autenticacao = null!;

    public FormUsuarios() => InitializeComponent();

    public FormUsuarios(SessaoUsuario sessao, AutenticacaoService autenticacao) : this()
    {
        AutorizacaoService.ExigirAdministrador(sessao);
        _sessao = sessao;
        _autenticacao = autenticacao;
        // Preenche o seletor com os valores do enum e oferece Caixa como padrão.
        cmbPerfil.DataSource = Enum.GetValues<PerfilUsuario>();
        cmbPerfil.SelectedItem = PerfilUsuario.Caixa;
    }

    private async void btnCadastrar_Click(object? sender, EventArgs e) =>
        await ExecutorSeguroUi.ExecutarAsync(this, async () =>
        {
            if (cmbPerfil.SelectedItem is not PerfilUsuario perfil)
                throw new ArgumentException("Selecione um perfil.");

            string senha = txtNovaSenha.Text;
            txtNovaSenha.Clear();
            await _autenticacao.CriarAsync(_sessao, txtNovoUsuario.Text, senha, perfil);
            txtNovoUsuario.Clear();
            MessageBox.Show(this, "Usuário cadastrado.", "MarketFlow");
        });
}
