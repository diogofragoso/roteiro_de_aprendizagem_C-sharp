using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;
using MarketFlowApp.Views.Helpers;

namespace MarketFlowApp.Views;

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
