namespace MarketFlowApp.Views;

partial class FormLogin
{
    private Label lblUsuario = null!;
    private TextBox txtUsuario = null!;
    private Label lblSenha = null!;
    private TextBox txtSenha = null!;
    private Panel pnlConfirmacao = null!;
    private Label lblConfirmarSenha = null!;
    private TextBox txtConfirmarSenha = null!;
    private Button btnEntrar = null!;
    private Button btnTestarConexao = null!;
    private Label lblStatusConexao = null!;

    private void InitializeComponent()
    {
        lblUsuario = new Label();
        txtUsuario = new TextBox();
        lblSenha = new Label();
        txtSenha = new TextBox();
        pnlConfirmacao = new Panel();
        lblConfirmarSenha = new Label();
        txtConfirmarSenha = new TextBox();
        btnEntrar = new Button();
        btnTestarConexao = new Button();
        lblStatusConexao = new Label();
        pnlConfirmacao.SuspendLayout();
        SuspendLayout();

        // lblUsuario
        lblUsuario.Name = "lblUsuario";
        lblUsuario.Location = new Point(24, 24);
        lblUsuario.Size = new Size(150, 26);
        lblUsuario.TabIndex = 0;
        lblUsuario.Text = "Usuário";

        // txtUsuario
        txtUsuario.Name = "txtUsuario";
        txtUsuario.Location = new Point(24, 50);
        txtUsuario.Size = new Size(416, 28);
        txtUsuario.TabIndex = 1;
        txtUsuario.MaxLength = 50;

        // lblSenha
        lblSenha.Name = "lblSenha";
        lblSenha.Location = new Point(24, 86);
        lblSenha.Size = new Size(150, 26);
        lblSenha.TabIndex = 2;
        lblSenha.Text = "Senha";

        // txtSenha
        txtSenha.Name = "txtSenha";
        txtSenha.Location = new Point(24, 112);
        txtSenha.Size = new Size(416, 28);
        txtSenha.TabIndex = 3;
        txtSenha.MaxLength = 128;
        txtSenha.UseSystemPasswordChar = true;

        // pnlConfirmacao
        pnlConfirmacao.Name = "pnlConfirmacao";
        pnlConfirmacao.Location = new Point(24, 150);
        pnlConfirmacao.Size = new Size(416, 58);
        pnlConfirmacao.TabIndex = 4;
        pnlConfirmacao.Controls.Add(lblConfirmarSenha);
        pnlConfirmacao.Controls.Add(txtConfirmarSenha);

        // lblConfirmarSenha
        lblConfirmarSenha.Name = "lblConfirmarSenha";
        lblConfirmarSenha.Location = new Point(0, 0);
        lblConfirmarSenha.Size = new Size(240, 26);
        lblConfirmarSenha.TabIndex = 0;
        lblConfirmarSenha.Text = "Confirme a senha";

        // txtConfirmarSenha
        txtConfirmarSenha.Name = "txtConfirmarSenha";
        txtConfirmarSenha.Location = new Point(0, 26);
        txtConfirmarSenha.Size = new Size(416, 28);
        txtConfirmarSenha.TabIndex = 1;
        txtConfirmarSenha.MaxLength = 128;
        txtConfirmarSenha.UseSystemPasswordChar = true;

        // btnEntrar
        btnEntrar.Name = "btnEntrar";
        btnEntrar.Location = new Point(24, 225);
        btnEntrar.Size = new Size(180, 34);
        btnEntrar.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnEntrar.TabIndex = 5;
        btnEntrar.Text = "Entrar";
        btnEntrar.UseVisualStyleBackColor = true;
        btnEntrar.Click += btnEntrar_Click;

        // btnTestarConexao
        btnTestarConexao.Name = "btnTestarConexao";
        btnTestarConexao.Location = new Point(222, 225);
        btnTestarConexao.Size = new Size(218, 34);
        btnTestarConexao.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnTestarConexao.TabIndex = 6;
        btnTestarConexao.Text = "Testar conexão";
        btnTestarConexao.UseVisualStyleBackColor = true;
        btnTestarConexao.Click += btnTestarConexao_Click;

        // lblStatusConexao
        lblStatusConexao.Name = "lblStatusConexao";
        lblStatusConexao.Location = new Point(24, 276);
        lblStatusConexao.Size = new Size(416, 62);
        lblStatusConexao.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblStatusConexao.TabIndex = 7;
        lblStatusConexao.Text = "Aguardando teste de conexão.";

        AutoScaleDimensions = new SizeF(7F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(464, 356);
        Controls.Add(lblUsuario);
        Controls.Add(txtUsuario);
        Controls.Add(lblSenha);
        Controls.Add(txtSenha);
        Controls.Add(pnlConfirmacao);
        Controls.Add(btnEntrar);
        Controls.Add(btnTestarConexao);
        Controls.Add(lblStatusConexao);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Name = "FormLogin";
        Text = "MarketFlow | Entrar";
        AcceptButton = btnEntrar;
        Shown += FormLogin_Shown;
        pnlConfirmacao.ResumeLayout(false);
        pnlConfirmacao.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }
}
