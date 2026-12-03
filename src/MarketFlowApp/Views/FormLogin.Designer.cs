namespace MarketFlowApp.Views;

partial class FormLogin
{
    private Label lblUsuario = null!;
    private TextBox txtUsuario = null!;
    private Label lblSenha = null!;
    private TextBox txtSenha = null!;
    private Button btnEntrar = null!;
    private Button btnTestarConexao = null!;
    private Label lblStatusConexao = null!;

    private void InitializeComponent()
    {
        lblUsuario = new Label();
        txtUsuario = new TextBox();
        lblSenha = new Label();
        txtSenha = new TextBox();
        btnEntrar = new Button();
        btnTestarConexao = new Button();
        lblStatusConexao = new Label();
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

        // btnEntrar
        btnEntrar.Name = "btnEntrar";
        btnEntrar.Location = new Point(24, 157);
        btnEntrar.Size = new Size(180, 34);
        btnEntrar.TabIndex = 4;
        btnEntrar.Text = "Entrar";
        btnEntrar.UseVisualStyleBackColor = true;
        btnEntrar.Click += btnEntrar_Click;

        // btnTestarConexao
        btnTestarConexao.Name = "btnTestarConexao";
        btnTestarConexao.Location = new Point(222, 157);
        btnTestarConexao.Size = new Size(218, 34);
        btnTestarConexao.TabIndex = 5;
        btnTestarConexao.Text = "Testar conexão";
        btnTestarConexao.UseVisualStyleBackColor = true;
        btnTestarConexao.Click += btnTestarConexao_Click;

        // lblStatusConexao
        lblStatusConexao.Name = "lblStatusConexao";
        lblStatusConexao.Location = new Point(24, 208);
        lblStatusConexao.Size = new Size(416, 62);
        lblStatusConexao.TabIndex = 6;
        lblStatusConexao.Text = "Aguardando teste de conexão.";

        AutoScaleDimensions = new SizeF(7F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(464, 288);
        Controls.Add(lblUsuario);
        Controls.Add(txtUsuario);
        Controls.Add(lblSenha);
        Controls.Add(txtSenha);
        Controls.Add(btnEntrar);
        Controls.Add(btnTestarConexao);
        Controls.Add(lblStatusConexao);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Name = "FormLogin";
        Text = "MarketFlow | Entrar";
        AcceptButton = btnEntrar;
        Shown += FormLogin_Shown;
        ResumeLayout(false);
        PerformLayout();
    }
}
