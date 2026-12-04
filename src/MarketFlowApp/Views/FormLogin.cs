using MarketFlowApp.Infrastructure;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;
using MarketFlowApp.Views.Helpers;
using MySqlConnector;

namespace MarketFlowApp.Views;

/// <summary>Alterna entre cadastro do primeiro administrador e login de uma conta existente.</summary>
public partial class FormLogin : FormBase
{
    private readonly AutenticacaoService _autenticacao = null!;
    private readonly bool _apenasPreparacao;
    private bool _primeiroAcesso = true;

    public SessaoUsuario? SessaoAutenticada { get; private set; }

    // O construtor sem parâmetros permite que o Designer do Windows Forms monte a interface.
    public FormLogin() => InitializeComponent();

    public FormLogin(AutenticacaoService autenticacao, bool apenasPreparacao = false) : this()
    {
        _autenticacao = autenticacao;
        _apenasPreparacao = apenasPreparacao;
        AtualizarModo(false, false, "Aguardando teste de conexão.");
    }

    private async void FormLogin_Shown(object? sender, EventArgs e) => await VerificarAcessoAsync();

    private async void btnTestarConexao_Click(object? sender, EventArgs e) => await VerificarAcessoAsync();

    private void AtualizarModo(bool primeiroAcesso, bool podeEntrar, string mensagem)
    {
        if (_primeiroAcesso != primeiroAcesso)
        {
            int espacoConfirmacao = pnlConfirmacao.Height + (pnlConfirmacao.Top - txtSenha.Bottom);
            ClientSize = new Size(ClientSize.Width, ClientSize.Height + (primeiroAcesso ? espacoConfirmacao : -espacoConfirmacao));
        }
        _primeiroAcesso = primeiroAcesso;
        pnlConfirmacao.Visible = primeiroAcesso;
        lblSenha.Text = primeiroAcesso ? "Senha (6 a 128 caracteres)" : "Senha";
        Text = primeiroAcesso ? "MarketFlow | Primeiro acesso" : "MarketFlow | Entrar";
        btnEntrar.Text = primeiroAcesso ? "Criar administrador" : "Entrar";
        btnEntrar.Enabled = podeEntrar;
        lblStatusConexao.Text = mensagem;
    }

    // A consulta à tabela de usuários testa o banco e identifica qual modo a janela deve mostrar.
    private Task VerificarAcessoAsync() => ExecutorSeguroUi.ExecutarAsync(this, async () =>
    {
        lblStatusConexao.Text = "Testando conexão…";
        btnEntrar.Enabled = false;
        try
        {
            bool primeiroAcesso = await _autenticacao.PrimeiroAcessoAsync();
            if (primeiroAcesso)
                AtualizarModo(true, true, "Crie a primeira conta para administrar o MarketFlow.");
            else
                MostrarLogin("Conectado ao MySQL. Entre com sua conta.");
        }
        catch (MySqlException ex)
        {
            MostrarFalhaDeConexao(ex);
        }
    });

    private void MostrarLogin(string mensagem) => AtualizarModo(false, !_apenasPreparacao,
        _apenasPreparacao ? "Já existe uma conta. Abra o MarketFlow normalmente para entrar." : mensagem);

    private void MostrarFalhaDeConexao(MySqlException ex)
    {
        string mensagem = ex.Number == 1146
            ? "Importe o script 001-usuarios.sql e clique em Testar conexão."
            : BancoDados.Diagnosticar(ex);
        AtualizarModo(false, false, mensagem);
    }

    private async void btnEntrar_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtUsuario.Text) || txtSenha.TextLength == 0)
        {
            lblStatusConexao.Text = "Preencha o usuário e a senha.";
            return;
        }

        string senha = txtSenha.Text;
        if (_primeiroAcesso && senha != txtConfirmarSenha.Text)
        {
            lblStatusConexao.Text = "Digite a mesma senha nos dois campos.";
            txtConfirmarSenha.SelectAll();
            txtConfirmarSenha.Focus();
            return;
        }

        SessaoUsuario? sessao = null;
        await ExecutorSeguroUi.ExecutarAsync(this, async () =>
        {
            txtSenha.Clear();
            txtConfirmarSenha.Clear();
            try
            {
                if (_primeiroAcesso)
                {
                    sessao = await _autenticacao.PrepararAdministradorAsync(txtUsuario.Text, senha);
                    if (sessao is null)
                        MostrarLogin("O primeiro administrador já foi criado. Entre com sua conta.");
                }
                else
                {
                    sessao = await _autenticacao.EntrarAsync(txtUsuario.Text, senha);
                    if (sessao is null)
                        lblStatusConexao.Text = "Usuário ou senha inválidos.";
                }
            }
            catch (ArgumentException ex)
            {
                lblStatusConexao.Text = ex.Message;
            }
            catch (MySqlException ex)
            {
                MostrarFalhaDeConexao(ex);
            }
        });

        if (sessao is null)
        {
            txtSenha.Focus();
            return;
        }

        // O Program usa o resultado do diálogo e a sessão para abrir a janela do perfil.
        SessaoAutenticada = sessao;
        DialogResult = DialogResult.OK;
        Close();
    }
}
