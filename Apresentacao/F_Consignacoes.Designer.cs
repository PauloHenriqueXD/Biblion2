namespace Biblion.Apresentacao
{
    partial class F_Consignacoes
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(F_Consignacoes));
            this.tbc_control = new System.Windows.Forms.TabControl();
            this.tbp_lista = new System.Windows.Forms.TabPage();
            this.dgv_consignacoes = new System.Windows.Forms.DataGridView();
            this.tbp_dados = new System.Windows.Forms.TabPage();
            this.gb_itens = new System.Windows.Forms.GroupBox();
            this.dgv_itens = new System.Windows.Forms.DataGridView();
            this.panel_addItem = new System.Windows.Forms.Panel();
            this.btn_devolverPendentes = new System.Windows.Forms.Button();
            this.btn_removerItem = new System.Windows.Forms.Button();
            this.btn_addItem = new System.Windows.Forms.Button();
            this.n_valorItem = new System.Windows.Forms.NumericUpDown();
            this.label11 = new System.Windows.Forms.Label();
            this.n_qtdItem = new System.Windows.Forms.NumericUpDown();
            this.label10 = new System.Windows.Forms.Label();
            this.cb_livro = new System.Windows.Forms.ComboBox();
            this.label9 = new System.Windows.Forms.Label();
            this.panel_totais = new System.Windows.Forms.Panel();
            this.lb_resumo = new System.Windows.Forms.Label();
            this.panel4 = new System.Windows.Forms.Panel();
            this.btn_cancelar = new System.Windows.Forms.Button();
            this.btn_gravar = new System.Windows.Forms.Button();
            this.panel3 = new System.Windows.Forms.Panel();
            this.tb_observacao = new System.Windows.Forms.TextBox();
            this.label12 = new System.Windows.Forms.Label();
            this.cb_status = new System.Windows.Forms.ComboBox();
            this.label5 = new System.Windows.Forms.Label();
            this.n_comissao = new System.Windows.Forms.NumericUpDown();
            this.label7 = new System.Windows.Forms.Label();
            this.dtp_previstaAcerto = new System.Windows.Forms.DateTimePicker();
            this.label6 = new System.Windows.Forms.Label();
            this.dtp_dataSaida = new System.Windows.Forms.DateTimePicker();
            this.label4 = new System.Windows.Forms.Label();
            this.cb_cliente = new System.Windows.Forms.ComboBox();
            this.label3 = new System.Windows.Forms.Label();
            this.tb_id = new System.Windows.Forms.TextBox();
            this.label8 = new System.Windows.Forms.Label();
            this.lb_registros = new System.Windows.Forms.Label();
            this.panel1 = new System.Windows.Forms.Panel();
            this.toolStrip1 = new System.Windows.Forms.ToolStrip();
            this.toolStripSeparator4 = new System.Windows.Forms.ToolStripSeparator();
            this.tsb_primeiro = new System.Windows.Forms.ToolStripButton();
            this.tsb_anterior = new System.Windows.Forms.ToolStripButton();
            this.tsb_proximo = new System.Windows.Forms.ToolStripButton();
            this.tsb_ultimo = new System.Windows.Forms.ToolStripButton();
            this.toolStripSeparator1 = new System.Windows.Forms.ToolStripSeparator();
            this.tsb_incluir = new System.Windows.Forms.ToolStripButton();
            this.tsb_alterar = new System.Windows.Forms.ToolStripButton();
            this.tsb_excluir = new System.Windows.Forms.ToolStripButton();
            this.toolStripSeparator2 = new System.Windows.Forms.ToolStripSeparator();
            this.tsb_sair = new System.Windows.Forms.ToolStripButton();
            this.toolStripSeparator3 = new System.Windows.Forms.ToolStripSeparator();
            this.gb_filtros = new System.Windows.Forms.GroupBox();
            this.cb_filtroStatus = new System.Windows.Forms.ComboBox();
            this.label1 = new System.Windows.Forms.Label();
            this.tb_filtroNome = new System.Windows.Forms.TextBox();
            this.label2 = new System.Windows.Forms.Label();
            this.panel2 = new System.Windows.Forms.Panel();
            this.tbc_control.SuspendLayout();
            this.tbp_lista.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgv_consignacoes)).BeginInit();
            this.tbp_dados.SuspendLayout();
            this.gb_itens.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgv_itens)).BeginInit();
            this.panel_addItem.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.n_valorItem)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.n_qtdItem)).BeginInit();
            this.panel_totais.SuspendLayout();
            this.panel4.SuspendLayout();
            this.panel3.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.n_comissao)).BeginInit();
            this.panel1.SuspendLayout();
            this.toolStrip1.SuspendLayout();
            this.gb_filtros.SuspendLayout();
            this.panel2.SuspendLayout();
            this.SuspendLayout();
            //
            // tbc_control
            //
            this.tbc_control.Controls.Add(this.tbp_lista);
            this.tbc_control.Controls.Add(this.tbp_dados);
            this.tbc_control.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tbc_control.Location = new System.Drawing.Point(0, 101);
            this.tbc_control.Name = "tbc_control";
            this.tbc_control.SelectedIndex = 0;
            this.tbc_control.Size = new System.Drawing.Size(971, 519);
            this.tbc_control.TabIndex = 22;
            this.tbc_control.KeyDown += new System.Windows.Forms.KeyEventHandler(this.tbc_control_KeyDown);
            //
            // tbp_lista
            //
            this.tbp_lista.Controls.Add(this.dgv_consignacoes);
            this.tbp_lista.Location = new System.Drawing.Point(4, 22);
            this.tbp_lista.Name = "tbp_lista";
            this.tbp_lista.Padding = new System.Windows.Forms.Padding(3);
            this.tbp_lista.Size = new System.Drawing.Size(963, 493);
            this.tbp_lista.TabIndex = 0;
            this.tbp_lista.Text = "Lista";
            this.tbp_lista.UseVisualStyleBackColor = true;
            //
            // dgv_consignacoes
            //
            this.dgv_consignacoes.AllowUserToAddRows = false;
            this.dgv_consignacoes.AllowUserToDeleteRows = false;
            this.dgv_consignacoes.AllowUserToResizeRows = false;
            this.dgv_consignacoes.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            dataGridViewCellStyle1.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle1.BackColor = System.Drawing.SystemColors.Control;
            dataGridViewCellStyle1.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle1.ForeColor = System.Drawing.SystemColors.WindowText;
            dataGridViewCellStyle1.SelectionBackColor = System.Drawing.SystemColors.Control;
            dataGridViewCellStyle1.SelectionForeColor = System.Drawing.SystemColors.WindowText;
            dataGridViewCellStyle1.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.dgv_consignacoes.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
            this.dgv_consignacoes.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgv_consignacoes.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgv_consignacoes.EnableHeadersVisualStyles = false;
            this.dgv_consignacoes.Location = new System.Drawing.Point(3, 3);
            this.dgv_consignacoes.MultiSelect = false;
            this.dgv_consignacoes.Name = "dgv_consignacoes";
            this.dgv_consignacoes.ReadOnly = true;
            this.dgv_consignacoes.RowHeadersVisible = false;
            this.dgv_consignacoes.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgv_consignacoes.Size = new System.Drawing.Size(957, 487);
            this.dgv_consignacoes.TabIndex = 13;
            this.dgv_consignacoes.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgv_consignacoes_CellDoubleClick);
            this.dgv_consignacoes.SelectionChanged += new System.EventHandler(this.dgv_consignacoes_SelectionChanged);
            //
            // tbp_dados
            //
            this.tbp_dados.Controls.Add(this.gb_itens);
            this.tbp_dados.Controls.Add(this.panel_totais);
            this.tbp_dados.Controls.Add(this.panel4);
            this.tbp_dados.Controls.Add(this.panel3);
            this.tbp_dados.Location = new System.Drawing.Point(4, 22);
            this.tbp_dados.Name = "tbp_dados";
            this.tbp_dados.Padding = new System.Windows.Forms.Padding(3);
            this.tbp_dados.Size = new System.Drawing.Size(963, 493);
            this.tbp_dados.TabIndex = 1;
            this.tbp_dados.Text = "Dados";
            this.tbp_dados.UseVisualStyleBackColor = true;
            //
            // gb_itens
            //
            this.gb_itens.Controls.Add(this.dgv_itens);
            this.gb_itens.Controls.Add(this.panel_addItem);
            this.gb_itens.Dock = System.Windows.Forms.DockStyle.Fill;
            this.gb_itens.Location = new System.Drawing.Point(3, 121);
            this.gb_itens.Name = "gb_itens";
            this.gb_itens.Size = new System.Drawing.Size(957, 299);
            this.gb_itens.TabIndex = 36;
            this.gb_itens.TabStop = false;
            this.gb_itens.Text = "Livros consignados";
            //
            // dgv_itens
            //
            this.dgv_itens.AllowUserToAddRows = false;
            this.dgv_itens.AllowUserToDeleteRows = false;
            this.dgv_itens.AllowUserToResizeRows = false;
            this.dgv_itens.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle2.BackColor = System.Drawing.SystemColors.Control;
            dataGridViewCellStyle2.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle2.ForeColor = System.Drawing.SystemColors.WindowText;
            dataGridViewCellStyle2.SelectionBackColor = System.Drawing.SystemColors.Control;
            dataGridViewCellStyle2.SelectionForeColor = System.Drawing.SystemColors.WindowText;
            dataGridViewCellStyle2.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.dgv_itens.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle2;
            this.dgv_itens.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgv_itens.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgv_itens.EnableHeadersVisualStyles = false;
            this.dgv_itens.Location = new System.Drawing.Point(3, 56);
            this.dgv_itens.MultiSelect = false;
            this.dgv_itens.Name = "dgv_itens";
            this.dgv_itens.ReadOnly = true;
            this.dgv_itens.RowHeadersVisible = false;
            this.dgv_itens.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.CellSelect;
            this.dgv_itens.Size = new System.Drawing.Size(951, 240);
            this.dgv_itens.TabIndex = 14;
            this.dgv_itens.CellEndEdit += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgv_itens_CellEndEdit);
            this.dgv_itens.DataError += new System.Windows.Forms.DataGridViewDataErrorEventHandler(this.dgv_itens_DataError);
            //
            // panel_addItem
            //
            this.panel_addItem.Controls.Add(this.btn_devolverPendentes);
            this.panel_addItem.Controls.Add(this.btn_removerItem);
            this.panel_addItem.Controls.Add(this.btn_addItem);
            this.panel_addItem.Controls.Add(this.n_valorItem);
            this.panel_addItem.Controls.Add(this.label11);
            this.panel_addItem.Controls.Add(this.n_qtdItem);
            this.panel_addItem.Controls.Add(this.label10);
            this.panel_addItem.Controls.Add(this.cb_livro);
            this.panel_addItem.Controls.Add(this.label9);
            this.panel_addItem.Dock = System.Windows.Forms.DockStyle.Top;
            this.panel_addItem.Location = new System.Drawing.Point(3, 16);
            this.panel_addItem.Name = "panel_addItem";
            this.panel_addItem.Size = new System.Drawing.Size(951, 40);
            this.panel_addItem.TabIndex = 0;
            //
            // btn_devolverPendentes
            //
            this.btn_devolverPendentes.Enabled = false;
            this.btn_devolverPendentes.Location = new System.Drawing.Point(800, 11);
            this.btn_devolverPendentes.Name = "btn_devolverPendentes";
            this.btn_devolverPendentes.Size = new System.Drawing.Size(140, 23);
            this.btn_devolverPendentes.TabIndex = 15;
            this.btn_devolverPendentes.Text = "Devolver pendentes";
            this.btn_devolverPendentes.UseVisualStyleBackColor = true;
            this.btn_devolverPendentes.Click += new System.EventHandler(this.btn_devolverPendentes_Click);
            //
            // btn_removerItem
            //
            this.btn_removerItem.Enabled = false;
            this.btn_removerItem.Location = new System.Drawing.Point(694, 11);
            this.btn_removerItem.Name = "btn_removerItem";
            this.btn_removerItem.Size = new System.Drawing.Size(100, 23);
            this.btn_removerItem.TabIndex = 14;
            this.btn_removerItem.Text = "Remover";
            this.btn_removerItem.UseVisualStyleBackColor = true;
            this.btn_removerItem.Click += new System.EventHandler(this.btn_removerItem_Click);
            //
            // btn_addItem
            //
            this.btn_addItem.Enabled = false;
            this.btn_addItem.Location = new System.Drawing.Point(588, 11);
            this.btn_addItem.Name = "btn_addItem";
            this.btn_addItem.Size = new System.Drawing.Size(100, 23);
            this.btn_addItem.TabIndex = 13;
            this.btn_addItem.Text = "Adicionar";
            this.btn_addItem.UseVisualStyleBackColor = true;
            this.btn_addItem.Click += new System.EventHandler(this.btn_addItem_Click);
            //
            // n_valorItem
            //
            this.n_valorItem.DecimalPlaces = 2;
            this.n_valorItem.Enabled = false;
            this.n_valorItem.Location = new System.Drawing.Point(488, 13);
            this.n_valorItem.Maximum = new decimal(new int[] {
            999999,
            0,
            0,
            0});
            this.n_valorItem.Name = "n_valorItem";
            this.n_valorItem.Size = new System.Drawing.Size(90, 20);
            this.n_valorItem.TabIndex = 12;
            this.n_valorItem.ThousandsSeparator = true;
            //
            // label11
            //
            this.label11.AutoSize = true;
            this.label11.Location = new System.Drawing.Point(436, 15);
            this.label11.Name = "label11";
            this.label11.Size = new System.Drawing.Size(48, 13);
            this.label11.TabIndex = 6;
            this.label11.Text = "Valor R$";
            //
            // n_qtdItem
            //
            this.n_qtdItem.Enabled = false;
            this.n_qtdItem.Location = new System.Drawing.Point(370, 13);
            this.n_qtdItem.Maximum = new decimal(new int[] {
            9999,
            0,
            0,
            0});
            this.n_qtdItem.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.n_qtdItem.Name = "n_qtdItem";
            this.n_qtdItem.Size = new System.Drawing.Size(60, 20);
            this.n_qtdItem.TabIndex = 11;
            this.n_qtdItem.Value = new decimal(new int[] {
            1,
            0,
            0,
            0});
            //
            // label10
            //
            this.label10.AutoSize = true;
            this.label10.Location = new System.Drawing.Point(342, 15);
            this.label10.Name = "label10";
            this.label10.Size = new System.Drawing.Size(27, 13);
            this.label10.TabIndex = 4;
            this.label10.Text = "Qtd.";
            //
            // cb_livro
            //
            this.cb_livro.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cb_livro.Enabled = false;
            this.cb_livro.FormattingEnabled = true;
            this.cb_livro.Location = new System.Drawing.Point(48, 12);
            this.cb_livro.Name = "cb_livro";
            this.cb_livro.Size = new System.Drawing.Size(285, 21);
            this.cb_livro.TabIndex = 10;
            //
            // label9
            //
            this.label9.AutoSize = true;
            this.label9.Location = new System.Drawing.Point(11, 15);
            this.label9.Name = "label9";
            this.label9.Size = new System.Drawing.Size(30, 13);
            this.label9.TabIndex = 0;
            this.label9.Text = "Livro";
            //
            // panel_totais
            //
            this.panel_totais.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.panel_totais.Controls.Add(this.lb_resumo);
            this.panel_totais.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panel_totais.Location = new System.Drawing.Point(3, 420);
            this.panel_totais.Name = "panel_totais";
            this.panel_totais.Size = new System.Drawing.Size(957, 30);
            this.panel_totais.TabIndex = 37;
            //
            // lb_resumo
            //
            this.lb_resumo.AutoSize = true;
            this.lb_resumo.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lb_resumo.Location = new System.Drawing.Point(8, 7);
            this.lb_resumo.Name = "lb_resumo";
            this.lb_resumo.Size = new System.Drawing.Size(0, 13);
            this.lb_resumo.TabIndex = 0;
            //
            // panel4
            //
            this.panel4.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.panel4.Controls.Add(this.btn_cancelar);
            this.panel4.Controls.Add(this.btn_gravar);
            this.panel4.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panel4.Location = new System.Drawing.Point(3, 450);
            this.panel4.Name = "panel4";
            this.panel4.Size = new System.Drawing.Size(957, 40);
            this.panel4.TabIndex = 35;
            //
            // btn_cancelar
            //
            this.btn_cancelar.Enabled = false;
            this.btn_cancelar.Location = new System.Drawing.Point(488, 3);
            this.btn_cancelar.Name = "btn_cancelar";
            this.btn_cancelar.Size = new System.Drawing.Size(126, 34);
            this.btn_cancelar.TabIndex = 21;
            this.btn_cancelar.Text = "Cancelar";
            this.btn_cancelar.UseVisualStyleBackColor = true;
            this.btn_cancelar.Click += new System.EventHandler(this.btn_cancelar_Click);
            //
            // btn_gravar
            //
            this.btn_gravar.Enabled = false;
            this.btn_gravar.Location = new System.Drawing.Point(273, 3);
            this.btn_gravar.Name = "btn_gravar";
            this.btn_gravar.Size = new System.Drawing.Size(128, 34);
            this.btn_gravar.TabIndex = 20;
            this.btn_gravar.Text = "Gravar";
            this.btn_gravar.UseVisualStyleBackColor = true;
            this.btn_gravar.Click += new System.EventHandler(this.btn_gravar_Click);
            //
            // panel3
            //
            this.panel3.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.panel3.Controls.Add(this.tb_observacao);
            this.panel3.Controls.Add(this.label12);
            this.panel3.Controls.Add(this.cb_status);
            this.panel3.Controls.Add(this.label5);
            this.panel3.Controls.Add(this.n_comissao);
            this.panel3.Controls.Add(this.label7);
            this.panel3.Controls.Add(this.dtp_previstaAcerto);
            this.panel3.Controls.Add(this.label6);
            this.panel3.Controls.Add(this.dtp_dataSaida);
            this.panel3.Controls.Add(this.label4);
            this.panel3.Controls.Add(this.cb_cliente);
            this.panel3.Controls.Add(this.label3);
            this.panel3.Controls.Add(this.tb_id);
            this.panel3.Controls.Add(this.label8);
            this.panel3.Dock = System.Windows.Forms.DockStyle.Top;
            this.panel3.Location = new System.Drawing.Point(3, 3);
            this.panel3.Name = "panel3";
            this.panel3.Size = new System.Drawing.Size(957, 118);
            this.panel3.TabIndex = 34;
            //
            // tb_observacao
            //
            this.tb_observacao.Enabled = false;
            this.tb_observacao.Location = new System.Drawing.Point(14, 84);
            this.tb_observacao.MaxLength = 500;
            this.tb_observacao.Name = "tb_observacao";
            this.tb_observacao.Size = new System.Drawing.Size(926, 20);
            this.tb_observacao.TabIndex = 7;
            //
            // label12
            //
            this.label12.AutoSize = true;
            this.label12.Location = new System.Drawing.Point(11, 68);
            this.label12.Name = "label12";
            this.label12.Size = new System.Drawing.Size(65, 13);
            this.label12.TabIndex = 40;
            this.label12.Text = "Observação";
            //
            // cb_status
            //
            this.cb_status.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cb_status.Enabled = false;
            this.cb_status.FormattingEnabled = true;
            this.cb_status.Location = new System.Drawing.Point(800, 24);
            this.cb_status.Name = "cb_status";
            this.cb_status.Size = new System.Drawing.Size(140, 21);
            this.cb_status.TabIndex = 6;
            //
            // label5
            //
            this.label5.AutoSize = true;
            this.label5.Location = new System.Drawing.Point(797, 8);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(37, 13);
            this.label5.TabIndex = 38;
            this.label5.Text = "Status";
            //
            // n_comissao
            //
            this.n_comissao.DecimalPlaces = 2;
            this.n_comissao.Enabled = false;
            this.n_comissao.Location = new System.Drawing.Point(704, 25);
            this.n_comissao.Name = "n_comissao";
            this.n_comissao.Size = new System.Drawing.Size(90, 20);
            this.n_comissao.TabIndex = 5;
            this.n_comissao.ValueChanged += new System.EventHandler(this.n_comissao_ValueChanged);
            //
            // label7
            //
            this.label7.AutoSize = true;
            this.label7.Location = new System.Drawing.Point(701, 8);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(66, 13);
            this.label7.TabIndex = 36;
            this.label7.Text = "Comissão %";
            //
            // dtp_previstaAcerto
            //
            this.dtp_previstaAcerto.Enabled = false;
            this.dtp_previstaAcerto.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtp_previstaAcerto.Location = new System.Drawing.Point(582, 25);
            this.dtp_previstaAcerto.Name = "dtp_previstaAcerto";
            this.dtp_previstaAcerto.Size = new System.Drawing.Size(116, 20);
            this.dtp_previstaAcerto.TabIndex = 4;
            //
            // label6
            //
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(579, 8);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(95, 13);
            this.label6.TabIndex = 34;
            this.label6.Text = "Previsão de Acerto";
            //
            // dtp_dataSaida
            //
            this.dtp_dataSaida.Enabled = false;
            this.dtp_dataSaida.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtp_dataSaida.Location = new System.Drawing.Point(460, 25);
            this.dtp_dataSaida.Name = "dtp_dataSaida";
            this.dtp_dataSaida.Size = new System.Drawing.Size(116, 20);
            this.dtp_dataSaida.TabIndex = 3;
            //
            // label4
            //
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(457, 8);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(77, 13);
            this.label4.TabIndex = 32;
            this.label4.Text = "Data de Saída";
            //
            // cb_cliente
            //
            this.cb_cliente.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cb_cliente.Enabled = false;
            this.cb_cliente.FormattingEnabled = true;
            this.cb_cliente.Location = new System.Drawing.Point(90, 24);
            this.cb_cliente.Name = "cb_cliente";
            this.cb_cliente.Size = new System.Drawing.Size(364, 21);
            this.cb_cliente.TabIndex = 2;
            //
            // label3
            //
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(87, 8);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(140, 13);
            this.label3.TabIndex = 28;
            this.label3.Text = "Cliente / Parceiro (consignatário)";
            //
            // tb_id
            //
            this.tb_id.Location = new System.Drawing.Point(14, 24);
            this.tb_id.Name = "tb_id";
            this.tb_id.ReadOnly = true;
            this.tb_id.Size = new System.Drawing.Size(70, 20);
            this.tb_id.TabIndex = 21;
            this.tb_id.TabStop = false;
            //
            // label8
            //
            this.label8.AutoSize = true;
            this.label8.Location = new System.Drawing.Point(11, 8);
            this.label8.Name = "label8";
            this.label8.Size = new System.Drawing.Size(18, 13);
            this.label8.TabIndex = 20;
            this.label8.Text = "ID";
            //
            // lb_registros
            //
            this.lb_registros.AutoSize = true;
            this.lb_registros.Location = new System.Drawing.Point(3, 0);
            this.lb_registros.Name = "lb_registros";
            this.lb_registros.Size = new System.Drawing.Size(0, 13);
            this.lb_registros.TabIndex = 0;
            //
            // panel1
            //
            this.panel1.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.panel1.Controls.Add(this.toolStrip1);
            this.panel1.Dock = System.Windows.Forms.DockStyle.Top;
            this.panel1.Location = new System.Drawing.Point(0, 44);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(971, 57);
            this.panel1.TabIndex = 19;
            //
            // toolStrip1
            //
            this.toolStrip1.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.toolStrip1.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
            this.toolStrip1.ImageScalingSize = new System.Drawing.Size(32, 32);
            this.toolStrip1.ImeMode = System.Windows.Forms.ImeMode.NoControl;
            this.toolStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.toolStripSeparator4,
            this.tsb_primeiro,
            this.tsb_anterior,
            this.tsb_proximo,
            this.tsb_ultimo,
            this.toolStripSeparator1,
            this.tsb_incluir,
            this.tsb_alterar,
            this.tsb_excluir,
            this.toolStripSeparator2,
            this.tsb_sair,
            this.toolStripSeparator3});
            this.toolStrip1.Location = new System.Drawing.Point(0, 0);
            this.toolStrip1.Name = "toolStrip1";
            this.toolStrip1.Padding = new System.Windows.Forms.Padding(0);
            this.toolStrip1.Size = new System.Drawing.Size(967, 54);
            this.toolStrip1.Stretch = true;
            this.toolStrip1.TabIndex = 0;
            //
            // toolStripSeparator4
            //
            this.toolStripSeparator4.Name = "toolStripSeparator4";
            this.toolStripSeparator4.Size = new System.Drawing.Size(6, 54);
            //
            // tsb_primeiro
            //
            this.tsb_primeiro.AutoSize = false;
            this.tsb_primeiro.Image = global::Biblion.Properties.Resources.arrow_top_15603;
            this.tsb_primeiro.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.None;
            this.tsb_primeiro.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.tsb_primeiro.Name = "tsb_primeiro";
            this.tsb_primeiro.Size = new System.Drawing.Size(56, 51);
            this.tsb_primeiro.Text = "Primeiro";
            this.tsb_primeiro.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.tsb_primeiro.Click += new System.EventHandler(this.tsb_primeiro_Click);
            //
            // tsb_anterior
            //
            this.tsb_anterior.AutoSize = false;
            this.tsb_anterior.Image = global::Biblion.Properties.Resources.arrow_left_15601;
            this.tsb_anterior.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.None;
            this.tsb_anterior.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.tsb_anterior.Name = "tsb_anterior";
            this.tsb_anterior.Size = new System.Drawing.Size(56, 51);
            this.tsb_anterior.Text = "Anterior";
            this.tsb_anterior.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.tsb_anterior.Click += new System.EventHandler(this.tsb_anterior_Click);
            //
            // tsb_proximo
            //
            this.tsb_proximo.AutoSize = false;
            this.tsb_proximo.Image = global::Biblion.Properties.Resources.arrow_right_15600;
            this.tsb_proximo.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.None;
            this.tsb_proximo.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.tsb_proximo.Name = "tsb_proximo";
            this.tsb_proximo.Size = new System.Drawing.Size(56, 51);
            this.tsb_proximo.Text = "Próximo";
            this.tsb_proximo.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.tsb_proximo.Click += new System.EventHandler(this.tsb_proximo_Click);
            //
            // tsb_ultimo
            //
            this.tsb_ultimo.AutoSize = false;
            this.tsb_ultimo.Image = global::Biblion.Properties.Resources.arrow_bottom_15602;
            this.tsb_ultimo.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.None;
            this.tsb_ultimo.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.tsb_ultimo.Name = "tsb_ultimo";
            this.tsb_ultimo.Size = new System.Drawing.Size(56, 51);
            this.tsb_ultimo.Text = "Último";
            this.tsb_ultimo.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.tsb_ultimo.Click += new System.EventHandler(this.tsb_ultimo_Click);
            //
            // toolStripSeparator1
            //
            this.toolStripSeparator1.Name = "toolStripSeparator1";
            this.toolStripSeparator1.Size = new System.Drawing.Size(6, 54);
            //
            // tsb_incluir
            //
            this.tsb_incluir.AutoSize = false;
            this.tsb_incluir.Image = global::Biblion.Properties.Resources.new_page_document_16676;
            this.tsb_incluir.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.None;
            this.tsb_incluir.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.tsb_incluir.Name = "tsb_incluir";
            this.tsb_incluir.Size = new System.Drawing.Size(56, 51);
            this.tsb_incluir.Text = "Incluir";
            this.tsb_incluir.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.tsb_incluir.Click += new System.EventHandler(this.tsb_incluir_Click);
            //
            // tsb_alterar
            //
            this.tsb_alterar.AutoSize = false;
            this.tsb_alterar.Image = global::Biblion.Properties.Resources.business_ordering_pencil_table_2333;
            this.tsb_alterar.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.None;
            this.tsb_alterar.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.tsb_alterar.Name = "tsb_alterar";
            this.tsb_alterar.Size = new System.Drawing.Size(56, 51);
            this.tsb_alterar.Text = "Alterar";
            this.tsb_alterar.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.tsb_alterar.Click += new System.EventHandler(this.tsb_alterar_Click);
            //
            // tsb_excluir
            //
            this.tsb_excluir.AutoSize = false;
            this.tsb_excluir.Image = global::Biblion.Properties.Resources.delete_remove_page_document_16678;
            this.tsb_excluir.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.None;
            this.tsb_excluir.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.tsb_excluir.Name = "tsb_excluir";
            this.tsb_excluir.Size = new System.Drawing.Size(56, 51);
            this.tsb_excluir.Text = "Excluir";
            this.tsb_excluir.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.tsb_excluir.Click += new System.EventHandler(this.tsb_excluir_Click);
            //
            // toolStripSeparator2
            //
            this.toolStripSeparator2.Name = "toolStripSeparator2";
            this.toolStripSeparator2.Size = new System.Drawing.Size(6, 54);
            //
            // tsb_sair
            //
            this.tsb_sair.AutoSize = false;
            this.tsb_sair.Image = global::Biblion.Properties.Resources.Logout_37127;
            this.tsb_sair.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.tsb_sair.Name = "tsb_sair";
            this.tsb_sair.Size = new System.Drawing.Size(56, 51);
            this.tsb_sair.Text = "Sair";
            this.tsb_sair.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.tsb_sair.Click += new System.EventHandler(this.tsb_sair_Click);
            //
            // toolStripSeparator3
            //
            this.toolStripSeparator3.Name = "toolStripSeparator3";
            this.toolStripSeparator3.Size = new System.Drawing.Size(6, 54);
            //
            // gb_filtros
            //
            this.gb_filtros.Controls.Add(this.cb_filtroStatus);
            this.gb_filtros.Controls.Add(this.label1);
            this.gb_filtros.Controls.Add(this.tb_filtroNome);
            this.gb_filtros.Controls.Add(this.label2);
            this.gb_filtros.Dock = System.Windows.Forms.DockStyle.Top;
            this.gb_filtros.Location = new System.Drawing.Point(0, 0);
            this.gb_filtros.Name = "gb_filtros";
            this.gb_filtros.Size = new System.Drawing.Size(971, 44);
            this.gb_filtros.TabIndex = 21;
            this.gb_filtros.TabStop = false;
            //
            // cb_filtroStatus
            //
            this.cb_filtroStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cb_filtroStatus.FormattingEnabled = true;
            this.cb_filtroStatus.Location = new System.Drawing.Point(393, 14);
            this.cb_filtroStatus.Name = "cb_filtroStatus";
            this.cb_filtroStatus.Size = new System.Drawing.Size(153, 21);
            this.cb_filtroStatus.TabIndex = 6;
            this.cb_filtroStatus.SelectedValueChanged += new System.EventHandler(this.cb_filtroStatus_SelectedValueChanged);
            //
            // label1
            //
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(347, 17);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(40, 13);
            this.label1.TabIndex = 5;
            this.label1.Text = "Status:";
            //
            // tb_filtroNome
            //
            this.tb_filtroNome.Location = new System.Drawing.Point(50, 14);
            this.tb_filtroNome.Name = "tb_filtroNome";
            this.tb_filtroNome.Size = new System.Drawing.Size(271, 20);
            this.tb_filtroNome.TabIndex = 4;
            this.tb_filtroNome.TextChanged += new System.EventHandler(this.tb_filtroNome_TextChanged);
            //
            // label2
            //
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(6, 16);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(42, 13);
            this.label2.TabIndex = 2;
            this.label2.Text = "Cliente:";
            //
            // panel2
            //
            this.panel2.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.panel2.Controls.Add(this.lb_registros);
            this.panel2.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panel2.Location = new System.Drawing.Point(0, 620);
            this.panel2.Name = "panel2";
            this.panel2.Size = new System.Drawing.Size(971, 20);
            this.panel2.TabIndex = 20;
            //
            // F_Consignacoes
            //
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.ClientSize = new System.Drawing.Size(971, 640);
            this.Controls.Add(this.tbc_control);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.gb_filtros);
            this.Controls.Add(this.panel2);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Name = "F_Consignacoes";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Consignação de Livros";
            this.Load += new System.EventHandler(this.F_Consignacoes_Load);
            this.Shown += new System.EventHandler(this.F_Consignacoes_Shown);
            this.tbc_control.ResumeLayout(false);
            this.tbp_lista.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgv_consignacoes)).EndInit();
            this.tbp_dados.ResumeLayout(false);
            this.gb_itens.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgv_itens)).EndInit();
            this.panel_addItem.ResumeLayout(false);
            this.panel_addItem.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.n_valorItem)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.n_qtdItem)).EndInit();
            this.panel_totais.ResumeLayout(false);
            this.panel_totais.PerformLayout();
            this.panel4.ResumeLayout(false);
            this.panel3.ResumeLayout(false);
            this.panel3.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.n_comissao)).EndInit();
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.toolStrip1.ResumeLayout(false);
            this.toolStrip1.PerformLayout();
            this.gb_filtros.ResumeLayout(false);
            this.gb_filtros.PerformLayout();
            this.panel2.ResumeLayout(false);
            this.panel2.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TabControl tbc_control;
        private System.Windows.Forms.TabPage tbp_lista;
        private System.Windows.Forms.DataGridView dgv_consignacoes;
        private System.Windows.Forms.TabPage tbp_dados;
        private System.Windows.Forms.GroupBox gb_itens;
        private System.Windows.Forms.DataGridView dgv_itens;
        private System.Windows.Forms.Panel panel_addItem;
        private System.Windows.Forms.Button btn_devolverPendentes;
        private System.Windows.Forms.Button btn_removerItem;
        private System.Windows.Forms.Button btn_addItem;
        private System.Windows.Forms.NumericUpDown n_valorItem;
        private System.Windows.Forms.Label label11;
        private System.Windows.Forms.NumericUpDown n_qtdItem;
        private System.Windows.Forms.Label label10;
        private System.Windows.Forms.ComboBox cb_livro;
        private System.Windows.Forms.Label label9;
        private System.Windows.Forms.Panel panel_totais;
        private System.Windows.Forms.Label lb_resumo;
        private System.Windows.Forms.Panel panel4;
        private System.Windows.Forms.Button btn_cancelar;
        private System.Windows.Forms.Button btn_gravar;
        private System.Windows.Forms.Panel panel3;
        private System.Windows.Forms.TextBox tb_observacao;
        private System.Windows.Forms.Label label12;
        private System.Windows.Forms.ComboBox cb_status;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.NumericUpDown n_comissao;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.DateTimePicker dtp_previstaAcerto;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.DateTimePicker dtp_dataSaida;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.ComboBox cb_cliente;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.TextBox tb_id;
        private System.Windows.Forms.Label label8;
        private System.Windows.Forms.Label lb_registros;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.ToolStrip toolStrip1;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator4;
        private System.Windows.Forms.ToolStripButton tsb_primeiro;
        private System.Windows.Forms.ToolStripButton tsb_anterior;
        private System.Windows.Forms.ToolStripButton tsb_proximo;
        private System.Windows.Forms.ToolStripButton tsb_ultimo;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator1;
        private System.Windows.Forms.ToolStripButton tsb_incluir;
        private System.Windows.Forms.ToolStripButton tsb_alterar;
        private System.Windows.Forms.ToolStripButton tsb_excluir;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator2;
        private System.Windows.Forms.ToolStripButton tsb_sair;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator3;
        private System.Windows.Forms.GroupBox gb_filtros;
        private System.Windows.Forms.ComboBox cb_filtroStatus;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.TextBox tb_filtroNome;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Panel panel2;
    }
}
