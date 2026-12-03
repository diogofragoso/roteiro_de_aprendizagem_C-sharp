namespace MarketFlowApp.Views;

partial class FormCaixa
{
    private Panel pnlEdicao = null!;
    private Label lblCodigoProduto = null!;
    private TextBox txtCodigoProduto = null!;
    private Label lblQuantidade = null!;
    private NumericUpDown numQuantidade = null!;
    private Button btnAdicionar = null!;
    private DataGridView dgvCarrinho = null!;
    private Button btnRemoverItem = null!;
    private Button btnCancelarVenda = null!;
    private Label lblFormaPagamento = null!;
    private ComboBox cmbFormaPagamento = null!;
    private Label lblValorRecebido = null!;
    private NumericUpDown numValorRecebido = null!;
    private Label lblTotal = null!;
    private Label lblTrocoPrevisto = null!;
    private Label lblStatusOperacao = null!;
    private Button btnFinalizarVenda = null!;
    private Button btnSair = null!;
    private DataGridViewTextBoxColumn colCodigo = null!;
    private DataGridViewTextBoxColumn colNome = null!;
    private DataGridViewTextBoxColumn colPreco = null!;
    private DataGridViewTextBoxColumn colQuantidade = null!;
    private DataGridViewTextBoxColumn colSubtotal = null!;

    private void InitializeComponent()
    {
        pnlEdicao = new Panel();
        lblCodigoProduto = new Label();
        txtCodigoProduto = new TextBox();
        lblQuantidade = new Label();
        numQuantidade = new NumericUpDown();
        btnAdicionar = new Button();
        dgvCarrinho = new DataGridView();
        btnRemoverItem = new Button();
        btnCancelarVenda = new Button();
        lblFormaPagamento = new Label();
        cmbFormaPagamento = new ComboBox();
        lblValorRecebido = new Label();
        numValorRecebido = new NumericUpDown();
        lblTotal = new Label();
        lblTrocoPrevisto = new Label();
        lblStatusOperacao = new Label();
        btnFinalizarVenda = new Button();
        btnSair = new Button();
        colCodigo = new DataGridViewTextBoxColumn();
        colNome = new DataGridViewTextBoxColumn();
        colPreco = new DataGridViewTextBoxColumn();
        colQuantidade = new DataGridViewTextBoxColumn();
        colSubtotal = new DataGridViewTextBoxColumn();
        ((System.ComponentModel.ISupportInitialize)numQuantidade).BeginInit();
        ((System.ComponentModel.ISupportInitialize)dgvCarrinho).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numValorRecebido).BeginInit();
        pnlEdicao.SuspendLayout();
        SuspendLayout();

        // pnlEdicao
        pnlEdicao.Name = "pnlEdicao";
        pnlEdicao.Location = new Point(24, 18);
        pnlEdicao.Size = new Size(802, 505);
        pnlEdicao.TabIndex = 0;
        pnlEdicao.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        // lblCodigoProduto
        lblCodigoProduto.Name = "lblCodigoProduto";
        lblCodigoProduto.Location = new Point(0, 0);
        lblCodigoProduto.Size = new Size(255, 26);
        lblCodigoProduto.TabIndex = 0;
        lblCodigoProduto.Text = "Código do produto";

        // txtCodigoProduto
        txtCodigoProduto.Name = "txtCodigoProduto";
        txtCodigoProduto.Location = new Point(0, 26);
        txtCodigoProduto.Size = new Size(256, 28);
        txtCodigoProduto.TabIndex = 1;
        txtCodigoProduto.MaxLength = 30;

        // lblQuantidade
        lblQuantidade.Name = "lblQuantidade";
        lblQuantidade.Location = new Point(276, 0);
        lblQuantidade.Size = new Size(130, 26);
        lblQuantidade.TabIndex = 2;
        lblQuantidade.Text = "Quantidade";

        // numQuantidade
        numQuantidade.Name = "numQuantidade";
        numQuantidade.Location = new Point(276, 26);
        numQuantidade.Size = new Size(124, 28);
        numQuantidade.TabIndex = 3;
        numQuantidade.Maximum = 2147483647M;
        numQuantidade.Minimum = 1M;
        numQuantidade.Value = 1M;

        // btnAdicionar
        btnAdicionar.Name = "btnAdicionar";
        btnAdicionar.Location = new Point(416, 22);
        btnAdicionar.Size = new Size(140, 34);
        btnAdicionar.TabIndex = 4;
        btnAdicionar.Text = "Adicionar";
        btnAdicionar.UseVisualStyleBackColor = true;
        btnAdicionar.Click += btnAdicionar_Click;

        // dgvCarrinho
        dgvCarrinho.Name = "dgvCarrinho";
        dgvCarrinho.Location = new Point(0, 71);
        dgvCarrinho.Size = new Size(802, 245);
        dgvCarrinho.TabIndex = 5;
        dgvCarrinho.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        dgvCarrinho.ReadOnly = true;
        dgvCarrinho.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvCarrinho.AllowUserToAddRows = false;
        dgvCarrinho.AllowUserToDeleteRows = false;
        dgvCarrinho.MultiSelect = false;
        dgvCarrinho.RowHeadersVisible = false;
        dgvCarrinho.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvCarrinho.BackgroundColor = SystemColors.Window;
        colCodigo.Name = "colCodigo";
        colCodigo.DataPropertyName = "Codigo";
        colCodigo.HeaderText = "Código";
        colNome.Name = "colNome";
        colNome.DataPropertyName = "Nome";
        colNome.HeaderText = "Produto";
        colPreco.Name = "colPreco";
        colPreco.DataPropertyName = "Preco";
        colPreco.HeaderText = "Preço";
        colPreco.DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" };
        colQuantidade.Name = "colQuantidade";
        colQuantidade.DataPropertyName = "Quantidade";
        colQuantidade.HeaderText = "Quantidade";
        colSubtotal.Name = "colSubtotal";
        colSubtotal.DataPropertyName = "Subtotal";
        colSubtotal.HeaderText = "Subtotal";
        colSubtotal.DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" };
        dgvCarrinho.Columns.AddRange(colCodigo, colNome, colPreco, colQuantidade, colSubtotal);

        // btnRemoverItem
        btnRemoverItem.Name = "btnRemoverItem";
        btnRemoverItem.Location = new Point(0, 329);
        btnRemoverItem.Size = new Size(152, 34);
        btnRemoverItem.TabIndex = 6;
        btnRemoverItem.Text = "Remover seleção";
        btnRemoverItem.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnRemoverItem.UseVisualStyleBackColor = true;
        btnRemoverItem.Click += btnRemoverItem_Click;

        // btnCancelarVenda
        btnCancelarVenda.Name = "btnCancelarVenda";
        btnCancelarVenda.Location = new Point(166, 329);
        btnCancelarVenda.Size = new Size(158, 34);
        btnCancelarVenda.TabIndex = 7;
        btnCancelarVenda.Text = "Descartar carrinho";
        btnCancelarVenda.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnCancelarVenda.UseVisualStyleBackColor = true;
        btnCancelarVenda.Click += btnCancelarVenda_Click;

        // lblFormaPagamento
        lblFormaPagamento.Name = "lblFormaPagamento";
        lblFormaPagamento.Location = new Point(0, 384);
        lblFormaPagamento.Size = new Size(180, 26);
        lblFormaPagamento.TabIndex = 8;
        lblFormaPagamento.Text = "Forma de pagamento";
        lblFormaPagamento.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        // cmbFormaPagamento
        cmbFormaPagamento.Name = "cmbFormaPagamento";
        cmbFormaPagamento.Location = new Point(0, 412);
        cmbFormaPagamento.Size = new Size(222, 29);
        cmbFormaPagamento.TabIndex = 9;
        cmbFormaPagamento.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbFormaPagamento.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        cmbFormaPagamento.SelectedIndexChanged += Pagamento_Alterado;

        // lblValorRecebido
        lblValorRecebido.Name = "lblValorRecebido";
        lblValorRecebido.Location = new Point(238, 384);
        lblValorRecebido.Size = new Size(177, 26);
        lblValorRecebido.TabIndex = 10;
        lblValorRecebido.Text = "Valor recebido (R$)";
        lblValorRecebido.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        // numValorRecebido
        numValorRecebido.Name = "numValorRecebido";
        numValorRecebido.Location = new Point(238, 412);
        numValorRecebido.Size = new Size(172, 28);
        numValorRecebido.TabIndex = 11;
        numValorRecebido.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        numValorRecebido.Maximum = 9999999999.99M;
        numValorRecebido.DecimalPlaces = 2;
        numValorRecebido.ThousandsSeparator = true;
        numValorRecebido.Value = 0;
        numValorRecebido.ValueChanged += Pagamento_Alterado;

        // lblTotal
        lblTotal.Name = "lblTotal";
        lblTotal.Location = new Point(432, 393);
        lblTotal.Size = new Size(370, 30);
        lblTotal.TabIndex = 12;
        lblTotal.Text = "Total previsto: R$ 0,00";
        lblTotal.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblTotal.Font = new Font("Segoe UI", 12F, FontStyle.Bold);

        // lblTrocoPrevisto
        lblTrocoPrevisto.Name = "lblTrocoPrevisto";
        lblTrocoPrevisto.Location = new Point(432, 431);
        lblTrocoPrevisto.Size = new Size(370, 26);
        lblTrocoPrevisto.TabIndex = 13;
        lblTrocoPrevisto.Text = "Troco previsto: —";
        lblTrocoPrevisto.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        // lblStatusOperacao
        lblStatusOperacao.Name = "lblStatusOperacao";
        lblStatusOperacao.Location = new Point(24, 531);
        lblStatusOperacao.Size = new Size(802, 37);
        lblStatusOperacao.TabIndex = 1;
        lblStatusOperacao.Text = "Adicione produtos para iniciar.";
        lblStatusOperacao.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        // btnFinalizarVenda
        btnFinalizarVenda.Name = "btnFinalizarVenda";
        btnFinalizarVenda.Location = new Point(24, 580);
        btnFinalizarVenda.Size = new Size(195, 34);
        btnFinalizarVenda.TabIndex = 2;
        btnFinalizarVenda.Text = "Finalizar venda";
        btnFinalizarVenda.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnFinalizarVenda.UseVisualStyleBackColor = true;
        btnFinalizarVenda.Enabled = false;
        btnFinalizarVenda.Click += btnFinalizarVenda_Click;

        // btnSair
        btnSair.Name = "btnSair";
        btnSair.Location = new Point(234, 580);
        btnSair.Size = new Size(150, 34);
        btnSair.TabIndex = 3;
        btnSair.Text = "Trocar usuário";
        btnSair.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnSair.UseVisualStyleBackColor = true;
        btnSair.Click += btnSair_Click;

        pnlEdicao.Controls.Add(lblCodigoProduto);
        pnlEdicao.Controls.Add(txtCodigoProduto);
        pnlEdicao.Controls.Add(lblQuantidade);
        pnlEdicao.Controls.Add(numQuantidade);
        pnlEdicao.Controls.Add(btnAdicionar);
        pnlEdicao.Controls.Add(dgvCarrinho);
        pnlEdicao.Controls.Add(btnRemoverItem);
        pnlEdicao.Controls.Add(btnCancelarVenda);
        pnlEdicao.Controls.Add(lblFormaPagamento);
        pnlEdicao.Controls.Add(cmbFormaPagamento);
        pnlEdicao.Controls.Add(lblValorRecebido);
        pnlEdicao.Controls.Add(numValorRecebido);
        pnlEdicao.Controls.Add(lblTotal);
        pnlEdicao.Controls.Add(lblTrocoPrevisto);
        AutoScaleDimensions = new SizeF(7F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(850, 630);
        Controls.Add(pnlEdicao);
        Controls.Add(lblStatusOperacao);
        Controls.Add(btnFinalizarVenda);
        Controls.Add(btnSair);
        MinimumSize = new Size(866, 669);
        Name = "FormCaixa";
        Text = "MarketFlow | Caixa";
        AcceptButton = btnAdicionar;
        FormClosing += FormCaixa_FormClosing;
        ((System.ComponentModel.ISupportInitialize)numQuantidade).EndInit();
        ((System.ComponentModel.ISupportInitialize)dgvCarrinho).EndInit();
        ((System.ComponentModel.ISupportInitialize)numValorRecebido).EndInit();
        pnlEdicao.ResumeLayout(false);
        pnlEdicao.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }
}
