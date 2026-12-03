namespace MarketFlowApp.Views;

partial class FormProdutos
{
    private Label lblBusca = null!;
    private TextBox txtBusca = null!;
    private Button btnBuscar = null!;
    private DataGridView dgvProdutos = null!;
    private Label lblEdicao = null!;
    private Label lblCodigo = null!;
    private TextBox txtCodigo = null!;
    private Label lblNome = null!;
    private TextBox txtNome = null!;
    private Label lblPreco = null!;
    private NumericUpDown numPreco = null!;
    private Button btnNovo = null!;
    private Button btnEditar = null!;
    private Button btnSalvar = null!;
    private Button btnInativar = null!;
    private Label lblReposicao = null!;
    private NumericUpDown numQtdReposicao = null!;
    private Button btnRepor = null!;
    private DataGridViewTextBoxColumn colCodigo = null!;
    private DataGridViewTextBoxColumn colNome = null!;
    private DataGridViewTextBoxColumn colPreco = null!;
    private DataGridViewTextBoxColumn colEstoque = null!;
    private DataGridViewCheckBoxColumn colAtivo = null!;

    private void InitializeComponent()
    {
        lblBusca = new Label();
        txtBusca = new TextBox();
        btnBuscar = new Button();
        dgvProdutos = new DataGridView();
        lblEdicao = new Label();
        lblCodigo = new Label();
        txtCodigo = new TextBox();
        lblNome = new Label();
        txtNome = new TextBox();
        lblPreco = new Label();
        numPreco = new NumericUpDown();
        btnNovo = new Button();
        btnEditar = new Button();
        btnSalvar = new Button();
        btnInativar = new Button();
        lblReposicao = new Label();
        numQtdReposicao = new NumericUpDown();
        btnRepor = new Button();
        colCodigo = new DataGridViewTextBoxColumn();
        colNome = new DataGridViewTextBoxColumn();
        colPreco = new DataGridViewTextBoxColumn();
        colEstoque = new DataGridViewTextBoxColumn();
        colAtivo = new DataGridViewCheckBoxColumn();
        ((System.ComponentModel.ISupportInitialize)dgvProdutos).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numPreco).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numQtdReposicao).BeginInit();
        SuspendLayout();

        // lblBusca
        lblBusca.Name = "lblBusca";
        lblBusca.Location = new Point(24, 18);
        lblBusca.Size = new Size(150, 26);
        lblBusca.TabIndex = 0;
        lblBusca.Text = "Nome ou código";

        // txtBusca
        txtBusca.Name = "txtBusca";
        txtBusca.Location = new Point(24, 44);
        txtBusca.Size = new Size(640, 28);
        txtBusca.TabIndex = 1;
        txtBusca.MaxLength = 120;
        txtBusca.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        // btnBuscar
        btnBuscar.Name = "btnBuscar";
        btnBuscar.Location = new Point(688, 40);
        btnBuscar.Size = new Size(134, 34);
        btnBuscar.TabIndex = 2;
        btnBuscar.Text = "Buscar";
        btnBuscar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnBuscar.UseVisualStyleBackColor = true;
        btnBuscar.Click += btnBuscar_Click;

        // dgvProdutos
        dgvProdutos.Name = "dgvProdutos";
        dgvProdutos.Location = new Point(24, 88);
        dgvProdutos.Size = new Size(798, 270);
        dgvProdutos.TabIndex = 3;
        dgvProdutos.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        dgvProdutos.ReadOnly = true;
        dgvProdutos.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvProdutos.AllowUserToAddRows = false;
        dgvProdutos.AllowUserToDeleteRows = false;
        dgvProdutos.MultiSelect = false;
        dgvProdutos.RowHeadersVisible = false;
        dgvProdutos.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvProdutos.BackgroundColor = SystemColors.Window;
        colCodigo.Name = "colCodigo";
        colCodigo.DataPropertyName = "Codigo";
        colCodigo.HeaderText = "Código";
        colNome.Name = "colNome";
        colNome.DataPropertyName = "Nome";
        colNome.HeaderText = "Nome";
        colPreco.Name = "colPreco";
        colPreco.DataPropertyName = "Preco";
        colPreco.HeaderText = "Preço";
        colPreco.DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" };
        colEstoque.Name = "colEstoque";
        colEstoque.DataPropertyName = "Estoque";
        colEstoque.HeaderText = "Estoque";
        colAtivo.Name = "colAtivo";
        colAtivo.DataPropertyName = "Ativo";
        colAtivo.HeaderText = "Ativo";
        dgvProdutos.Columns.AddRange(colCodigo, colNome, colPreco, colEstoque, colAtivo);

        // lblEdicao
        lblEdicao.Name = "lblEdicao";
        lblEdicao.Location = new Point(24, 369);
        lblEdicao.Size = new Size(798, 26);
        lblEdicao.TabIndex = 4;
        lblEdicao.Text = "Novo produto";
        lblEdicao.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblEdicao.Font = new Font("Segoe UI", 11F, FontStyle.Bold);

        // lblCodigo
        lblCodigo.Name = "lblCodigo";
        lblCodigo.Location = new Point(24, 406);
        lblCodigo.Size = new Size(140, 26);
        lblCodigo.TabIndex = 5;
        lblCodigo.Text = "Código";
        lblCodigo.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        // txtCodigo
        txtCodigo.Name = "txtCodigo";
        txtCodigo.Location = new Point(24, 430);
        txtCodigo.Size = new Size(153, 28);
        txtCodigo.TabIndex = 6;
        txtCodigo.MaxLength = 30;
        txtCodigo.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        // lblNome
        lblNome.Name = "lblNome";
        lblNome.Location = new Point(192, 406);
        lblNome.Size = new Size(140, 26);
        lblNome.TabIndex = 7;
        lblNome.Text = "Nome";
        lblNome.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        // txtNome
        txtNome.Name = "txtNome";
        txtNome.Location = new Point(192, 430);
        txtNome.Size = new Size(337, 28);
        txtNome.TabIndex = 8;
        txtNome.MaxLength = 120;
        txtNome.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        // lblPreco
        lblPreco.Name = "lblPreco";
        lblPreco.Location = new Point(544, 406);
        lblPreco.Size = new Size(140, 26);
        lblPreco.TabIndex = 9;
        lblPreco.Text = "Preço (R$)";
        lblPreco.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        // numPreco
        numPreco.Name = "numPreco";
        numPreco.Location = new Point(544, 430);
        numPreco.Size = new Size(130, 28);
        numPreco.TabIndex = 10;
        numPreco.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        numPreco.Maximum = 99999999.99M;
        numPreco.DecimalPlaces = 2;
        numPreco.ThousandsSeparator = true;
        numPreco.Value = 0;

        // btnNovo
        btnNovo.Name = "btnNovo";
        btnNovo.Location = new Point(24, 474);
        btnNovo.Size = new Size(125, 34);
        btnNovo.TabIndex = 11;
        btnNovo.Text = "Novo";
        btnNovo.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnNovo.UseVisualStyleBackColor = true;
        btnNovo.Click += btnNovo_Click;

        // btnEditar
        btnEditar.Name = "btnEditar";
        btnEditar.Location = new Point(161, 474);
        btnEditar.Size = new Size(125, 34);
        btnEditar.TabIndex = 12;
        btnEditar.Text = "Editar seleção";
        btnEditar.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnEditar.UseVisualStyleBackColor = true;
        btnEditar.Click += btnEditar_Click;

        // btnSalvar
        btnSalvar.Name = "btnSalvar";
        btnSalvar.Location = new Point(298, 474);
        btnSalvar.Size = new Size(125, 34);
        btnSalvar.TabIndex = 13;
        btnSalvar.Text = "Salvar";
        btnSalvar.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnSalvar.UseVisualStyleBackColor = true;
        btnSalvar.Click += btnSalvar_Click;

        // btnInativar
        btnInativar.Name = "btnInativar";
        btnInativar.Location = new Point(435, 474);
        btnInativar.Size = new Size(142, 34);
        btnInativar.TabIndex = 14;
        btnInativar.Text = "Inativar seleção";
        btnInativar.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnInativar.UseVisualStyleBackColor = true;
        btnInativar.Click += btnInativar_Click;

        // lblReposicao
        lblReposicao.Name = "lblReposicao";
        lblReposicao.Location = new Point(24, 529);
        lblReposicao.Size = new Size(158, 26);
        lblReposicao.TabIndex = 15;
        lblReposicao.Text = "Unidades para repor";
        lblReposicao.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        // numQtdReposicao
        numQtdReposicao.Name = "numQtdReposicao";
        numQtdReposicao.Location = new Point(186, 527);
        numQtdReposicao.Size = new Size(142, 28);
        numQtdReposicao.TabIndex = 16;
        numQtdReposicao.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        numQtdReposicao.Maximum = 2147483647M;
        numQtdReposicao.Minimum = 1M;
        numQtdReposicao.ThousandsSeparator = true;
        numQtdReposicao.Value = 1M;

        // btnRepor
        btnRepor.Name = "btnRepor";
        btnRepor.Location = new Point(340, 522);
        btnRepor.Size = new Size(143, 34);
        btnRepor.TabIndex = 17;
        btnRepor.Text = "Repor seleção";
        btnRepor.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnRepor.UseVisualStyleBackColor = true;
        btnRepor.Click += btnRepor_Click;

        AutoScaleDimensions = new SizeF(7F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(846, 570);
        Controls.Add(lblBusca);
        Controls.Add(txtBusca);
        Controls.Add(btnBuscar);
        Controls.Add(dgvProdutos);
        Controls.Add(lblEdicao);
        Controls.Add(lblCodigo);
        Controls.Add(txtCodigo);
        Controls.Add(lblNome);
        Controls.Add(txtNome);
        Controls.Add(lblPreco);
        Controls.Add(numPreco);
        Controls.Add(btnNovo);
        Controls.Add(btnEditar);
        Controls.Add(btnSalvar);
        Controls.Add(btnInativar);
        Controls.Add(lblReposicao);
        Controls.Add(numQtdReposicao);
        Controls.Add(btnRepor);
        MinimumSize = new Size(862, 609);
        Name = "FormProdutos";
        Text = "MarketFlow | Produtos e estoque";
        Shown += FormProdutos_Shown;
        ((System.ComponentModel.ISupportInitialize)dgvProdutos).EndInit();
        ((System.ComponentModel.ISupportInitialize)numPreco).EndInit();
        ((System.ComponentModel.ISupportInitialize)numQtdReposicao).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }
}
