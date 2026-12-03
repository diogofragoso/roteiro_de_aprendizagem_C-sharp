using MarketFlowApp.Infrastructure;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;
using MarketFlowApp.Views.Helpers;
using MySqlConnector;

namespace MarketFlowApp.Views;

public partial class FormLogin : FormBase
{
    private readonly MySqlDataSource _banco = null!;
    private readonly AutenticacaoService _autenticacao = null!;
    private readonly bool _prepararAdmin;

    public SessaoUsuario? SessaoAutenticada { get; private set; }

    public FormLogin() => InitializeComponent();

    public FormLogin(MySqlDataSource banco, AutenticacaoService autenticacao, bool prepararAdmin = false) : this()
    {
        _banco = banco;
        _autenticacao = autenticacao;
        _prepararAdmin = prepararAdmin;
        if (prepararAdmin)
        {
            Text = "MarketFlow | Primeiro administrador";
            btnEntrar.Text = "Criar administrador";
        }
    }

    private async void FormLogin_Shown(object? sender, EventArgs e) => await TestarConexaoAsync();

    private async void btnTestarConexao_Click(object? sender, EventArgs e) => await TestarConexaoAsync();

    private Task TestarConexaoAsync() => ExecutorSeguroUi.ExecutarAsync(this, async () =>
    {
        lblStatusConexao.Text = "Testando conexão…";
        try
        {
            await BancoDados.TestarConexaoAsync(_banco);
            lblStatusConexao.Text = "Conectado ao MySQL.";
        }
        catch (MySqlException ex)
        {
            lblStatusConexao.Text = BancoDados.Diagnosticar(ex);
        }
    });

    private async void btnEntrar_Click(object? sender, EventArgs e)
    {
        await ExecutorSeguroUi.ExecutarAsync(this, async () =>
        {
            if (string.IsNullOrWhiteSpace(txtUsuario.Text) || txtSenha.TextLength == 0)
                throw new ArgumentException("Preencha o usuário e a senha.");

            string senha = txtSenha.Text;
            txtSenha.Clear();
            if (_prepararAdmin)
            {
                await _autenticacao.PrepararAdministradorAsync(txtUsuario.Text, senha);
                MessageBox.Show(this, "Administrador criado. Inicie o aplicativo sem --preparar-admin.", "MarketFlow");
            }
            else
            {
                SessaoAutenticada = await _autenticacao.EntrarAsync(txtUsuario.Text, senha);
                if (SessaoAutenticada is null)
                    throw new ArgumentException("Usuário ou senha inválidos.");
            }
            DialogResult = DialogResult.OK;
            Close();
        });
    }
}
