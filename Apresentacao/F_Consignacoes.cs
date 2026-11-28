using Biblion.Entities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Biblion.Apresentacao
{
    /// <summary>
    /// Consignação de livros: registra os livros entregues a um cliente/parceiro, quantos foram vendidos
    /// e devolvidos, e calcula o acerto (valor vendido - comissão = valor a receber).
    /// Segue a mesma estrutura das demais telas (aba Lista / aba Dados, barra de navegação e Gravar/Cancelar).
    /// </summary>
    public partial class F_Consignacoes : Form
    {
        public F_Consignacoes()
        {
            InitializeComponent();
            consignacaoController = new ConsignacaoController(); // Inicializa o controller (e cria as tabelas, se preciso)
        }

        private ConsignacaoController consignacaoController;
        private string tipoAcao = "";
        private DataTable dtItens;   // itens da consignação que está na aba Dados
        private bool carregandoTela = false;

        private static readonly CultureInfo ptBR = new CultureInfo("pt-BR");

        #region Navegação e atalhos (igual às outras telas)

        private void tsb_sair_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void tsb_primeiro_Click(object sender, EventArgs e)
        {
            Globais.primeiro(dgv_consignacoes);
        }

        private void tsb_anterior_Click(object sender, EventArgs e)
        {
            Globais.anterior(dgv_consignacoes);
        }

        private void tsb_proximo_Click(object sender, EventArgs e)
        {
            Globais.proximo(dgv_consignacoes);
        }

        private void tsb_ultimo_Click(object sender, EventArgs e)
        {
            Globais.ultimo(dgv_consignacoes);
        }

        private void tbc_control_KeyDown(object sender, KeyEventArgs e)
        {
            Globais.ControleDeKeys(dgv_consignacoes, tbc_control, e, tipoAcao);
        }

        #endregion

        #region Carga da tela

        private void F_Consignacoes_Load(object sender, EventArgs e)
        {
            carregandoTela = true;

            //Popular ComboBox Filtro Status (Todos = T | Aberta = A | Finalizada = F | Cancelada = C)
            Dictionary<string, string> st = new Dictionary<string, string>();
            st.Add("T", "Todos");
            st.Add("A", "Aberta");
            st.Add("F", "Finalizada");
            st.Add("C", "Cancelada");
            cb_filtroStatus.DataSource = new BindingSource(st, null);
            cb_filtroStatus.DisplayMember = "Value";
            cb_filtroStatus.ValueMember = "Key";

            //Popular ComboBox Status (Aberta = A | Finalizada = F | Cancelada = C)
            Dictionary<string, string> status = new Dictionary<string, string>();
            status.Add("A", "Aberta");
            status.Add("F", "Finalizada");
            status.Add("C", "Cancelada");
            cb_status.DataSource = new BindingSource(status, null);
            cb_status.DisplayMember = "Value";
            cb_status.ValueMember = "Key";

            //Popular ComboBox Clientes (todos, ordenados por nome)
            var clientes = new ClienteController().ObterCliente()
                .OrderBy(c => c.Nome)
                .Select(c => new KeyValuePair<int, string>(c.Id, c.Nome))
                .ToList();
            if (clientes.Any())
            {
                cb_cliente.DataSource = new BindingSource(clientes, null);
                cb_cliente.DisplayMember = "Value";
                cb_cliente.ValueMember = "Key";
            }

            //Popular ComboBox Livros (somente livros ativos)
            var livros = new LivroController().ObterLivros()
                .Where(l => l.Status == "A")
                .OrderBy(l => l.Titulo)
                .Select(l => new KeyValuePair<int, string>(l.Id, l.Titulo))
                .ToList();
            if (livros.Any())
            {
                cb_livro.DataSource = new BindingSource(livros, null);
                cb_livro.DisplayMember = "Value";
                cb_livro.ValueMember = "Key";
            }

            // Estrutura da grid de itens
            CriarTabelaItens();

            carregandoTela = false;

            // Carregando dados na Grid
            carregarGrid();

            if (dgv_consignacoes.Rows.Count > 0)
            {
                Globais.primeiro(dgv_consignacoes);
            }
            else
            {
                LimparFormulario();
            }

            dgv_consignacoes.Focus();
        }

        private void F_Consignacoes_Shown(object sender, EventArgs e)
        {
            dgv_consignacoes.Focus();

            if (cb_cliente.Items.Count == 0 || cb_livro.Items.Count == 0)
            {
                MessageBox.Show("Para registrar consignações é preciso ter ao menos um cliente e um livro ativo cadastrados.",
                    "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void CriarTabelaItens()
        {
            dtItens = new DataTable();
            dtItens.Columns.Add("LivroId", typeof(int));
            dtItens.Columns.Add("Livro", typeof(string));
            dtItens.Columns.Add("Qtd.", typeof(int));
            dtItens.Columns.Add("Vendidos", typeof(int));
            dtItens.Columns.Add("Devolvidos", typeof(int));
            dtItens.Columns.Add("Pendentes", typeof(int));
            dtItens.Columns.Add("Valor Unit.", typeof(decimal));
            dtItens.Columns.Add("Total Vendido", typeof(decimal));

            // As colunas são (re)geradas pelo DataGridView quando ele é exibido, então a configuração
            // delas é feita no DataBindingComplete; configurar só aqui seria perdido.
            dgv_itens.DataBindingComplete += (s, ev) => ConfigurarColunasItens();
            dgv_itens.DataSource = dtItens;
        }

        private void ConfigurarColunasItens()
        {
            if (!dgv_itens.Columns.Contains("LivroId")) return;

            dgv_itens.Columns["LivroId"].Visible = false;
            dgv_itens.Columns["Livro"].FillWeight = 250;

            // Somente estas colunas podem ser editadas pelo usuário; as demais são calculadas
            foreach (DataGridViewColumn col in dgv_itens.Columns)
            {
                col.ReadOnly = !(col.Name == "Qtd." || col.Name == "Vendidos" || col.Name == "Devolvidos" || col.Name == "Valor Unit.");
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
            }
            dgv_itens.Columns["Valor Unit."].DefaultCellStyle.Format = "N2";
            dgv_itens.Columns["Total Vendido"].DefaultCellStyle.Format = "N2";
            dgv_itens.Columns["Pendentes"].DefaultCellStyle.BackColor = System.Drawing.Color.LightYellow;
            dgv_itens.Columns["Total Vendido"].DefaultCellStyle.BackColor = System.Drawing.Color.LightYellow;
        }

        #endregion

        #region Grid principal (aba Lista)

        private string contaResultados()
        {
            //Função para pegar resultados de um grid e informar em um lb
            string resultados = dgv_consignacoes.Rows.Count.ToString();
            return lb_registros.Text = resultados + " Regs";
        }

        private void carregarGrid()
        {
            atualizaDados();
        }

        private void atualizaDados()
        {
            if (carregandoTela) return;

            try
            {
                string termo = tb_filtroNome.Text.Trim();

                string status = "T"; // Valor padrão (Todos)
                if (cb_filtroStatus.SelectedItem != null)
                {
                    status = ((KeyValuePair<string, string>)cb_filtroStatus.SelectedItem).Key;
                }

                dgv_consignacoes.DataSource = consignacaoController.ListarParaGrid(termo, status);

                dgv_consignacoes.Columns["Id"].FillWeight = 40;
                dgv_consignacoes.Columns["Cliente"].FillWeight = 250;
                dgv_consignacoes.Columns["Vendido (R$)"].DefaultCellStyle.Format = "N2";

                contaResultados();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao Filtrar Grid: " + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void tb_filtroNome_TextChanged(object sender, EventArgs e)
        {
            atualizaDados();
        }

        private void cb_filtroStatus_SelectedValueChanged(object sender, EventArgs e)
        {
            atualizaDados();
        }

        private void dgv_consignacoes_SelectionChanged(object sender, EventArgs e)
        {
            // Enquanto estiver incluindo/alterando, não sobrescreve os campos que o usuário está editando
            if (!string.IsNullOrEmpty(tipoAcao)) return;
            if (dgv_consignacoes.CurrentRow == null) return;

            if (int.TryParse(dgv_consignacoes.CurrentRow.Cells["Id"].Value?.ToString(), out int id))
            {
                Consignacoes consignacao = consignacaoController.ObterConsignacaoPorId(id);
                if (consignacao != null)
                {
                    PreencherFormulario(consignacao);
                }
            }
        }

        private void dgv_consignacoes_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return; // clique no cabeçalho
            tsb_alterar_Click(sender, e);
        }

        #endregion

        #region Formulário (aba Dados)

        private void PreencherFormulario(Consignacoes c)
        {
            tb_id.Text = c.Id.ToString();
            if (cb_cliente.Items.Count > 0) cb_cliente.SelectedValue = c.ClienteId;
            dtp_dataSaida.Value = c.DataSaida;
            dtp_previstaAcerto.Value = c.DataPrevistaAcerto;
            n_comissao.Value = Math.Min(Math.Max(c.Comissao, n_comissao.Minimum), n_comissao.Maximum);
            cb_status.SelectedValue = c.Status;
            tb_observacao.Text = c.Observacao;

            dtItens.Rows.Clear();
            foreach (var item in c.Itens)
            {
                AdicionarLinhaItem(item.LivroId, item.LivroTitulo, item.Quantidade, item.QuantidadeVendida, item.QuantidadeDevolvida, item.ValorUnitario);
            }
            AtualizarResumo();
        }

        private void LimparFormulario()
        {
            tb_id.Clear();
            if (cb_cliente.Items.Count > 0) cb_cliente.SelectedIndex = 0;
            dtp_dataSaida.Value = DateTime.Today;
            dtp_previstaAcerto.Value = DateTime.Today.AddDays(30);
            n_comissao.Value = 0;
            if (cb_status.Items.Count > 0) cb_status.SelectedIndex = 0;
            tb_observacao.Clear();
            n_qtdItem.Value = 1;
            n_valorItem.Value = 0;
            dtItens.Rows.Clear();
            AtualizarResumo();
        }

        private void HabilitarCampos(bool habilitar)
        {
            cb_cliente.Enabled = habilitar;
            dtp_dataSaida.Enabled = habilitar;
            dtp_previstaAcerto.Enabled = habilitar;
            n_comissao.Enabled = habilitar;
            cb_status.Enabled = habilitar;
            tb_observacao.Enabled = habilitar;
            cb_livro.Enabled = habilitar;
            n_qtdItem.Enabled = habilitar;
            n_valorItem.Enabled = habilitar;
            btn_addItem.Enabled = habilitar;
            btn_removerItem.Enabled = habilitar;
            btn_devolverPendentes.Enabled = habilitar;
            dgv_itens.ReadOnly = !habilitar;

            // Reaplica o ReadOnly das colunas calculadas (o ReadOnly da grid sobrescreve o das colunas)
            if (habilitar)
            {
                ConfigurarColunasItens();
            }
        }

        private void alterarDados()
        {
            tbc_control.SelectedTab = tbp_dados;
            HabilitarCampos(true);
            List<Button> listaDeBotoes = new List<Button> { btn_gravar, btn_cancelar };
            Globais.ConfiguraBotoes(tipoAcao, listaDeBotoes, tsb_primeiro, tsb_anterior, tsb_proximo, tsb_ultimo, tsb_excluir, tsb_incluir, tsb_alterar, tsb_sair);
            cb_cliente.Focus();
        }

        private void FinalizarEdicao()
        {
            tbc_control.SelectedTab = tbp_lista;
            HabilitarCampos(false);
            tipoAcao = null;
            List<Button> listaDeBotoes = new List<Button> { btn_gravar, btn_cancelar };
            Globais.ConfiguraBotoes(tipoAcao, listaDeBotoes, tsb_primeiro, tsb_anterior, tsb_proximo, tsb_ultimo, tsb_excluir, tsb_incluir, tsb_alterar, tsb_sair);
        }

        private Consignacoes MontarConsignacao()
        {
            var c = new Consignacoes
            {
                Id = int.TryParse(tb_id.Text, out int id) ? id : 0,
                ClienteId = cb_cliente.SelectedValue is int clienteId ? clienteId : 0,
                DataSaida = dtp_dataSaida.Value.Date,
                DataPrevistaAcerto = dtp_previstaAcerto.Value.Date,
                Comissao = n_comissao.Value,
                Observacao = tb_observacao.Text.Trim(),
                Status = cb_status.SelectedValue?.ToString() ?? "A"
            };

            foreach (DataRow row in dtItens.Rows)
            {
                c.Itens.Add(new ConsignacaoItens
                {
                    LivroId = row.Field<int>("LivroId"),
                    LivroTitulo = row.Field<string>("Livro"),
                    Quantidade = row.Field<int?>("Qtd.") ?? 0,
                    QuantidadeVendida = row.Field<int?>("Vendidos") ?? 0,
                    QuantidadeDevolvida = row.Field<int?>("Devolvidos") ?? 0,
                    ValorUnitario = row.Field<decimal?>("Valor Unit.") ?? 0
                });
            }

            return c;
        }

        #endregion

        #region Itens da consignação

        private void AdicionarLinhaItem(int livroId, string titulo, int qtd, int vendidos, int devolvidos, decimal valor)
        {
            dtItens.Rows.Add(livroId, titulo, qtd, vendidos, devolvidos, qtd - vendidos - devolvidos, valor, vendidos * valor);
        }

        private void btn_addItem_Click(object sender, EventArgs e)
        {
            if (!(cb_livro.SelectedValue is int livroId))
            {
                MessageBox.Show("Selecione um livro.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // O mesmo livro não entra duas vezes: a quantidade é somada na linha existente
            DataRow existente = dtItens.AsEnumerable().FirstOrDefault(r => r.Field<int>("LivroId") == livroId);
            if (existente != null)
            {
                existente["Qtd."] = (existente.Field<int?>("Qtd.") ?? 0) + (int)n_qtdItem.Value;
                RecalcularLinha(existente);
            }
            else
            {
                string titulo = ((KeyValuePair<int, string>)cb_livro.SelectedItem).Value;
                AdicionarLinhaItem(livroId, titulo, (int)n_qtdItem.Value, 0, 0, n_valorItem.Value);
            }

            AtualizarResumo();
            n_qtdItem.Value = 1;
            cb_livro.Focus();
        }

        private void btn_removerItem_Click(object sender, EventArgs e)
        {
            if (dgv_itens.CurrentRow == null)
            {
                MessageBox.Show("Selecione um livro na lista para remover.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            dgv_itens.EndEdit();
            dtItens.Rows.RemoveAt(dgv_itens.CurrentRow.Index);
            AtualizarResumo();
        }

        /// <summary>
        /// Atalho para o acerto: tudo o que não foi vendido é marcado como devolvido.
        /// </summary>
        private void btn_devolverPendentes_Click(object sender, EventArgs e)
        {
            dgv_itens.EndEdit();
            foreach (DataRow row in dtItens.Rows)
            {
                int qtd = row.Field<int?>("Qtd.") ?? 0;
                int vendidos = row.Field<int?>("Vendidos") ?? 0;
                row["Devolvidos"] = Math.Max(0, qtd - vendidos);
                RecalcularLinha(row);
            }
            AtualizarResumo();
        }

        private void dgv_itens_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dtItens.Rows.Count) return;

            DataRow row = dtItens.Rows[e.RowIndex];

            // Campos vazios viram zero
            foreach (string col in new[] { "Qtd.", "Vendidos", "Devolvidos" })
                if (row[col] == DBNull.Value) row[col] = 0;
            if (row["Valor Unit."] == DBNull.Value) row["Valor Unit."] = 0m;

            RecalcularLinha(row);
            AtualizarResumo();

            if (row.Field<int>("Pendentes") < 0)
            {
                MessageBox.Show("Vendidos + devolvidos não pode passar da quantidade enviada.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void dgv_itens_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            // Evita a caixa de erro padrão do Windows quando o usuário digita texto em uma coluna numérica
            MessageBox.Show("Valor inválido. Digite apenas números.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            e.ThrowException = false;
            e.Cancel = true;
        }

        private void RecalcularLinha(DataRow row)
        {
            int qtd = row.Field<int?>("Qtd.") ?? 0;
            int vendidos = row.Field<int?>("Vendidos") ?? 0;
            int devolvidos = row.Field<int?>("Devolvidos") ?? 0;
            decimal valor = row.Field<decimal?>("Valor Unit.") ?? 0;

            row["Pendentes"] = qtd - vendidos - devolvidos;
            row["Total Vendido"] = vendidos * valor;
        }

        private void n_comissao_ValueChanged(object sender, EventArgs e)
        {
            AtualizarResumo();
        }

        private void AtualizarResumo()
        {
            if (dtItens == null) return;

            Consignacoes c = MontarConsignacao();
            lb_resumo.Text = string.Format(ptBR,
                "Livros: {0}   |   Pendentes: {1}   |   Consignado: {2:C}   |   Vendido: {3:C}   |   Comissão ({4:N2}%): {5:C}   |   A receber: {6:C}",
                c.TotalLivros, c.TotalPendentes, c.ValorConsignado, c.ValorVendido, c.Comissao, c.ValorComissao, c.ValorReceber);
        }

        #endregion

        #region Incluir / Alterar / Excluir / Gravar / Cancelar

        private void tsb_incluir_Click(object sender, EventArgs e)
        {
            tipoAcao = "inclusao";
            LimparFormulario();
            tb_id.Text = Globais.gerarNovoID("tbconsignacoes").ToString();
            alterarDados();
        }

        private void tsb_alterar_Click(object sender, EventArgs e)
        {
            if (dgv_consignacoes.CurrentRow == null)
            {
                MessageBox.Show("Selecione um registro para alterar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            tipoAcao = "alteracao";
            alterarDados();
        }

        private void tsb_excluir_Click(object sender, EventArgs e)
        {
            if (dgv_consignacoes.CurrentRow == null)
            {
                MessageBox.Show("Selecione um registro para excluir.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int id = Convert.ToInt32(dgv_consignacoes.CurrentRow.Cells["Id"].Value);
            string cliente = dgv_consignacoes.CurrentRow.Cells["Cliente"].Value?.ToString();

            var confirmacao = MessageBox.Show($"Tem certeza de que deseja excluir a consignação nº {id} ({cliente})?\nOs livros dela também serão removidos.",
                                              "Confirmar Exclusão",
                                              MessageBoxButtons.YesNo,
                                              MessageBoxIcon.Warning,
                                              MessageBoxDefaultButton.Button2);

            if (confirmacao == DialogResult.Yes)
            {
                if (consignacaoController.ExcluirConsignacao(id))
                {
                    carregarGrid();
                    if (dgv_consignacoes.Rows.Count == 0) LimparFormulario();
                    MessageBox.Show("Registro excluído com sucesso!", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Não foi possível excluir o registro.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btn_gravar_Click(object sender, EventArgs e)
        {
            dgv_itens.EndEdit(); // confirma uma célula que ainda esteja em edição

            bool inclusao = tipoAcao == "inclusao";
            if (!inclusao && tipoAcao != "alteracao")
            {
                MessageBox.Show("Erro ao salvar dados");
                return;
            }

            Consignacoes consignacao = MontarConsignacao();

            // O controller valida as regras (cliente, itens, quantidades, finalização) e grava tudo em uma transação
            if (!consignacaoController.Salvar(consignacao, inclusao))
            {
                return; // mantém os dados na tela para o usuário corrigir
            }

            int idGravado = consignacao.Id;
            MessageBox.Show(inclusao ? "Consignação cadastrada com sucesso!" : "Consignação atualizada com sucesso!");

            if (inclusao && MessageBox.Show("Deseja Cadastrar mais um registro?", "Atenção!", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                carregarGrid();
                LimparFormulario();
                tb_id.Text = Globais.gerarNovoID("tbconsignacoes").ToString();
                tbc_control.SelectedTab = tbp_dados;
                cb_cliente.Focus();
                return;
            }

            FinalizarEdicao();
            carregarGrid();
            SelecionarConsignacao(idGravado);
        }

        private void btn_cancelar_Click(object sender, EventArgs e)
        {
            FinalizarEdicao();

            // Recarrega o registro selecionado (descarta o que foi digitado)
            if (dgv_consignacoes.Rows.Count > 0)
            {
                dgv_consignacoes_SelectionChanged(dgv_consignacoes, EventArgs.Empty);
            }
            else
            {
                LimparFormulario();
            }
        }

        private void SelecionarConsignacao(int id)
        {
            foreach (DataGridViewRow row in dgv_consignacoes.Rows)
            {
                if (Convert.ToInt32(row.Cells["Id"].Value) == id)
                {
                    dgv_consignacoes.CurrentCell = row.Cells[0];
                    row.Selected = true;
                    return;
                }
            }
        }

        #endregion
    }
}
