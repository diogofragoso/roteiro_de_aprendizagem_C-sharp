namespace MarketFlowApp.Views;

partial class FormRelatorioVendas
{
    private Label lblInicio = null!;
    private DateTimePicker dtpDataInicial = null!;
    private Label lblFim = null!;
    private DateTimePicker dtpDataFinal = null!;
    private Button btnConsultar = null!;
    private DataGridView dgvVendas = null!;
    private Label lblQuantidadeVendas = null!;
    private Label lblFaturamentoTotal = null!;
    private DataGridViewTextBoxColumn colId = null!;
    private DataGridViewTextBoxColumn colCriadoEmLocal = null!;
    private DataGridViewTextBoxColumn colUsername = null!;
    private DataGridViewTextBoxColumn colFormaPagamento = null!;
    private DataGridViewTextBoxColumn colTotal = null!;

    private void InitializeComponent()
    {
        lblInicio = new Label();
        dtpDataInicial = new DateTimePicker();
        lblFim = new Label();
        dtpDataFinal = new DateTimePicker();
        btnConsultar = new Button();
        dgvVendas = new DataGridView();
        lblQuantidadeVendas = new Label();
        lblFaturamentoTotal = new Label();
        colId = new DataGridViewTextBoxColumn();
        colCriadoEmLocal = new DataGridViewTextBoxColumn();
        colUsername = new DataGridViewTextBoxColumn();
        colFormaPagamento = new DataGridViewTextBoxColumn();
        colTotal = new DataGridViewTextBoxColumn();
        ((System.ComponentModel.ISupportInitialize)dgvVendas).BeginInit();
        SuspendLayout();

        // lblInicio
        lblInicio.Name = "lblInicio";
        lblInicio.Location = new Point(24, 18);
        lblInicio.Size = new Size(150, 26);
        lblInicio.TabIndex = 0;
        lblInicio.Text = "Data inicial";

        // dtpDataInicial
        dtpDataInicial.Name = "dtpDataInicial";
        dtpDataInicial.Location = new Point(24, 44);
        dtpDataInicial.Size = new Size(149, 28);
        dtpDataInicial.TabIndex = 1;
        dtpDataInicial.Format = DateTimePickerFormat.Short;

        // lblFim
        lblFim.Name = "lblFim";
        lblFim.Location = new Point(190, 18);
        lblFim.Size = new Size(150, 26);
        lblFim.TabIndex = 2;
        lblFim.Text = "Data final";

        // dtpDataFinal
        dtpDataFinal.Name = "dtpDataFinal";
        dtpDataFinal.Location = new Point(190, 44);
        dtpDataFinal.Size = new Size(149, 28);
        dtpDataFinal.TabIndex = 3;
        dtpDataFinal.Format = DateTimePickerFormat.Short;

        // btnConsultar
        btnConsultar.Name = "btnConsultar";
        btnConsultar.Location = new Point(355, 40);
        btnConsultar.Size = new Size(145, 34);
        btnConsultar.TabIndex = 4;
        btnConsultar.Text = "Consultar";
        btnConsultar.UseVisualStyleBackColor = true;
        btnConsultar.Click += btnConsultar_Click;

        // dgvVendas
        dgvVendas.Name = "dgvVendas";
        dgvVendas.Location = new Point(24, 88);
        dgvVendas.Size = new Size(742, 340);
        dgvVendas.TabIndex = 5;
        dgvVendas.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        dgvVendas.ReadOnly = true;
        dgvVendas.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvVendas.AllowUserToAddRows = false;
        dgvVendas.AllowUserToDeleteRows = false;
        dgvVendas.MultiSelect = false;
        dgvVendas.RowHeadersVisible = false;
        dgvVendas.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvVendas.BackgroundColor = SystemColors.Window;
        colId.Name = "colId";
        colId.DataPropertyName = "Id";
        colId.HeaderText = "Venda";
        colCriadoEmLocal.Name = "colCriadoEmLocal";
        colCriadoEmLocal.DataPropertyName = "CriadoEmLocal";
        colCriadoEmLocal.HeaderText = "Data e hora";
        colCriadoEmLocal.DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy HH:mm:ss" };
        colUsername.Name = "colUsername";
        colUsername.DataPropertyName = "Username";
        colUsername.HeaderText = "Operador";
        colFormaPagamento.Name = "colFormaPagamento";
        colFormaPagamento.DataPropertyName = "FormaPagamento";
        colFormaPagamento.HeaderText = "Pagamento";
        colTotal.Name = "colTotal";
        colTotal.DataPropertyName = "Total";
        colTotal.HeaderText = "Total";
        colTotal.DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" };
        dgvVendas.Columns.AddRange(colId, colCriadoEmLocal, colUsername, colFormaPagamento, colTotal);

        // lblQuantidadeVendas
        lblQuantidadeVendas.Name = "lblQuantidadeVendas";
        lblQuantidadeVendas.Location = new Point(24, 443);
        lblQuantidadeVendas.Size = new Size(165, 26);
        lblQuantidadeVendas.TabIndex = 6;
        lblQuantidadeVendas.Text = "Vendas: 0";
        lblQuantidadeVendas.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        // lblFaturamentoTotal
        lblFaturamentoTotal.Name = "lblFaturamentoTotal";
        lblFaturamentoTotal.Location = new Point(205, 443);
        lblFaturamentoTotal.Size = new Size(480, 26);
        lblFaturamentoTotal.TabIndex = 7;
        lblFaturamentoTotal.Text = "Faturamento: R$ 0,00";
        lblFaturamentoTotal.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        AutoScaleDimensions = new SizeF(7F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(790, 484);
        Controls.Add(lblInicio);
        Controls.Add(dtpDataInicial);
        Controls.Add(lblFim);
        Controls.Add(dtpDataFinal);
        Controls.Add(btnConsultar);
        Controls.Add(dgvVendas);
        Controls.Add(lblQuantidadeVendas);
        Controls.Add(lblFaturamentoTotal);
        MinimumSize = new Size(806, 523);
        Name = "FormRelatorioVendas";
        Text = "MarketFlow | Relatório de vendas";
        AcceptButton = btnConsultar;
        ((System.ComponentModel.ISupportInitialize)dgvVendas).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }
}
