namespace MarketFlowApp.Views;

partial class FormMenuAdmin
{
    private Label lblBoasVindas = null!;
    private Button btnProdutos = null!;
    private Button btnUsuarios = null!;
    private Button btnRelatorio = null!;
    private Button btnSair = null!;

    private void InitializeComponent()
    {
        lblBoasVindas = new Label();
        btnProdutos = new Button();
        btnUsuarios = new Button();
        btnRelatorio = new Button();
        btnSair = new Button();
        SuspendLayout();

        // lblBoasVindas
        lblBoasVindas.Name = "lblBoasVindas";
        lblBoasVindas.Location = new Point(24, 24);
        lblBoasVindas.Size = new Size(416, 30);
        lblBoasVindas.TabIndex = 0;
        lblBoasVindas.Text = "Administração";
        lblBoasVindas.Font = new Font("Segoe UI", 13F, FontStyle.Bold);

        // btnProdutos
        btnProdutos.Name = "btnProdutos";
        btnProdutos.Location = new Point(24, 70);
        btnProdutos.Size = new Size(200, 34);
        btnProdutos.TabIndex = 1;
        btnProdutos.Text = "Produtos e estoque";
        btnProdutos.UseVisualStyleBackColor = true;
        btnProdutos.Click += btnProdutos_Click;

        // btnUsuarios
        btnUsuarios.Name = "btnUsuarios";
        btnUsuarios.Location = new Point(240, 70);
        btnUsuarios.Size = new Size(200, 34);
        btnUsuarios.TabIndex = 2;
        btnUsuarios.Text = "Usuários";
        btnUsuarios.UseVisualStyleBackColor = true;
        btnUsuarios.Click += btnUsuarios_Click;

        // btnRelatorio
        btnRelatorio.Name = "btnRelatorio";
        btnRelatorio.Location = new Point(24, 120);
        btnRelatorio.Size = new Size(200, 34);
        btnRelatorio.TabIndex = 3;
        btnRelatorio.Text = "Relatório de vendas";
        btnRelatorio.UseVisualStyleBackColor = true;
        btnRelatorio.Click += btnRelatorio_Click;

        // btnSair
        btnSair.Name = "btnSair";
        btnSair.Location = new Point(24, 185);
        btnSair.Size = new Size(200, 34);
        btnSair.TabIndex = 4;
        btnSair.Text = "Trocar usuário";
        btnSair.UseVisualStyleBackColor = true;
        btnSair.Click += btnSair_Click;

        AutoScaleDimensions = new SizeF(7F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(464, 244);
        Controls.Add(lblBoasVindas);
        Controls.Add(btnProdutos);
        Controls.Add(btnUsuarios);
        Controls.Add(btnRelatorio);
        Controls.Add(btnSair);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Name = "FormMenuAdmin";
        Text = "MarketFlow | Administração";
        ResumeLayout(false);
        PerformLayout();
    }
}
