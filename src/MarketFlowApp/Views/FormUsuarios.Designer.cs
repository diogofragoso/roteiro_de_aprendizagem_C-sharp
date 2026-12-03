namespace MarketFlowApp.Views;

partial class FormUsuarios
{
    private Label lblNovoUsuario = null!;
    private TextBox txtNovoUsuario = null!;
    private Label lblNovaSenha = null!;
    private TextBox txtNovaSenha = null!;
    private Label lblPerfil = null!;
    private ComboBox cmbPerfil = null!;
    private Button btnCadastrar = null!;

    private void InitializeComponent()
    {
        lblNovoUsuario = new Label();
        txtNovoUsuario = new TextBox();
        lblNovaSenha = new Label();
        txtNovaSenha = new TextBox();
        lblPerfil = new Label();
        cmbPerfil = new ComboBox();
        btnCadastrar = new Button();
        SuspendLayout();

        // lblNovoUsuario
        lblNovoUsuario.Name = "lblNovoUsuario";
        lblNovoUsuario.Location = new Point(24, 21);
        lblNovoUsuario.Size = new Size(150, 26);
        lblNovoUsuario.TabIndex = 0;
        lblNovoUsuario.Text = "Usuário";

        // txtNovoUsuario
        txtNovoUsuario.Name = "txtNovoUsuario";
        txtNovoUsuario.Location = new Point(24, 47);
        txtNovoUsuario.Size = new Size(416, 28);
        txtNovoUsuario.TabIndex = 1;
        txtNovoUsuario.MaxLength = 50;

        // lblNovaSenha
        lblNovaSenha.Name = "lblNovaSenha";
        lblNovaSenha.Location = new Point(24, 88);
        lblNovaSenha.Size = new Size(416, 26);
        lblNovaSenha.TabIndex = 2;
        lblNovaSenha.Text = "Senha (12 a 128 caracteres)";

        // txtNovaSenha
        txtNovaSenha.Name = "txtNovaSenha";
        txtNovaSenha.Location = new Point(24, 114);
        txtNovaSenha.Size = new Size(416, 28);
        txtNovaSenha.TabIndex = 3;
        txtNovaSenha.MaxLength = 128;
        txtNovaSenha.UseSystemPasswordChar = true;

        // lblPerfil
        lblPerfil.Name = "lblPerfil";
        lblPerfil.Location = new Point(24, 155);
        lblPerfil.Size = new Size(150, 26);
        lblPerfil.TabIndex = 4;
        lblPerfil.Text = "Perfil";

        // cmbPerfil
        cmbPerfil.Name = "cmbPerfil";
        cmbPerfil.Location = new Point(24, 181);
        cmbPerfil.Size = new Size(416, 29);
        cmbPerfil.TabIndex = 5;
        cmbPerfil.DropDownStyle = ComboBoxStyle.DropDownList;

        // btnCadastrar
        btnCadastrar.Name = "btnCadastrar";
        btnCadastrar.Location = new Point(24, 235);
        btnCadastrar.Size = new Size(180, 34);
        btnCadastrar.TabIndex = 6;
        btnCadastrar.Text = "Cadastrar";
        btnCadastrar.UseVisualStyleBackColor = true;
        btnCadastrar.Click += btnCadastrar_Click;

        AutoScaleDimensions = new SizeF(7F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(464, 308);
        Controls.Add(lblNovoUsuario);
        Controls.Add(txtNovoUsuario);
        Controls.Add(lblNovaSenha);
        Controls.Add(txtNovaSenha);
        Controls.Add(lblPerfil);
        Controls.Add(cmbPerfil);
        Controls.Add(btnCadastrar);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Name = "FormUsuarios";
        Text = "MarketFlow | Cadastro de usuários";
        AcceptButton = btnCadastrar;
        ResumeLayout(false);
        PerformLayout();
    }
}
