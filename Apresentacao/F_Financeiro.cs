using Biblion.DAL;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Biblion.Apresentacao
{
    /// <summary>Contas a pagar e a receber (lançamentos manuais e os gerados por vendas, compras, multas e consignações).</summary>
    public class F_Financeiro : F_CadastroBase
    {
        private readonly FinanceiroController controller = new FinanceiroController();
        private readonly TextBox tb_id, tb_descricao, tb_origem, tb_situacao, tb_pagamento, tb_observacao;
        private readonly ComboBox cb_tipo, cb_cliente, cb_fornecedor, cb_filtroTipo;
        private readonly NumericUpDown nud_valor;
        private readonly DateTimePicker dtp_vencimento;
        private readonly Label lb_totais;

        public F_Financeiro()
        {
            Text = "Financeiro - Contas a Pagar e a Receber";

            // filtro extra por tipo
            gb_filtros.Controls.Add(new Label { Text = "Tipo:", AutoSize = true, Location = new Point(560, 17) });
            cb_filtroTipo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(596, 14), Width = 120 };
            gb_filtros.Controls.Add(cb_filtroTipo);
            Ui.PreencherCombo(cb_filtroTipo, Ui.Opcoes("T", "Todos", "R", "A receber", "P", "A pagar"));
            cb_filtroTipo.SelectedValueChanged += (s, e) => AtualizarLista();
            lb_totais = new Label { AutoSize = true, Location = new Point(724, 9), Font = new Font(Font.FontFamily, 7.5f) };
            gb_filtros.Controls.Add(lb_totais);

            tb_id = CampoId();
            cb_tipo = Campo("Tipo", NovoCombo(), 90, 8, 130);
            tb_descricao = Campo("Descrição", new TextBox(), 226, 8, 520);
            nud_valor = Campo("Valor (R$)", new NumericUpDown { Maximum = 10000000, DecimalPlaces = 2, ThousandsSeparator = true }, 752, 8, 184);
            cb_cliente = Campo("Cliente (a receber)", NovoCombo(), 14, 52, 340);
            cb_fornecedor = Campo("Fornecedor (a pagar)", NovoCombo(), 360, 52, 340);
            dtp_vencimento = Campo("Vencimento", new DateTimePicker { Format = DateTimePickerFormat.Short }, 706, 52, 230);
            tb_origem = Campo("Origem", new TextBox { ReadOnly = true }, 14, 96, 160);
            tb_situacao = Campo("Status", new TextBox { ReadOnly = true }, 180, 96, 160);
            tb_pagamento = Campo("Data do pagamento", new TextBox { ReadOnly = true }, 346, 96, 160);
            tb_observacao = Campo("Observação", new TextBox(), 512, 96, 424);

            AdicionarBotao("Baixar", Properties.Resources.funcoes, Baixar);
            AdicionarBotao("Estornar", Properties.Resources.funcoes2, Estornar);
            AdicionarBotao("Cancelar", Properties.Resources.delete_remove_page_document_16678, CancelarLancamento);
            AdicionarBotao("Exportar", Properties.Resources.funcoes, () => Ui.ExportarCsv(dgv_lista, "financeiro"));
        }

        protected override string RotuloFiltro => "Descrição/Nome:";
        protected override Control PrimeiroCampo => cb_tipo;
        protected override Dictionary<string, string> OpcoesFiltroStatus() =>
            Ui.Opcoes("A", "Em aberto", "V", "Vencidos", "P", "Pagos/Recebidos", "C", "Cancelados", "T", "Todos");

        protected override void PrepararTela()
        {
            Ui.PreencherCombo(cb_tipo, Ui.Opcoes("R", "A receber", "P", "A pagar"));
            Ui.PreencherCombo(cb_cliente, Banco.Consultar("SELECT id, nome FROM tbcliente ORDER BY nome"), "id", "nome", "(nenhum)");
            Ui.PreencherCombo(cb_fornecedor, Banco.Consultar("SELECT id, nome FROM tbfornecedores ORDER BY nome"), "id", "nome", "(nenhum)");
        }

        protected override DataTable Listar(string termo, string status)
        {
            string tipo = cb_filtroTipo == null ? "T" : Ui.ValorTexto(cb_filtroTipo);
            AtualizarTotais();
            return controller.Listar(termo, tipo == "" ? "T" : tipo, status);
        }

        private void AtualizarTotais()
        {
            try
            {
                decimal[] t = controller.Totais();
                lb_totais.Text = $"Em aberto  a receber: {Ui.Moeda(t[0])} (vencido {Ui.Moeda(t[2])})\n" +
                                 $"Em aberto  a pagar:   {Ui.Moeda(t[1])} (vencido {Ui.Moeda(t[3])})";
            }
            catch { lb_totais.Text = ""; }
        }

        protected override void AjustarGrid(DataGridView dgv)
        {
            foreach (DataGridViewRow row in dgv.Rows)
            {
                string s = row.Cells["Status"].Value?.ToString();
                if (s == "VENCIDO") row.DefaultCellStyle.ForeColor = Color.Firebrick;
                else if (s == "Cancelado") row.DefaultCellStyle.ForeColor = Color.Gray;
                else if (s == "Pago" || s == "Recebido") row.DefaultCellStyle.ForeColor = Color.DarkGreen;
            }
        }

        protected override void CarregarRegistro(int id)
        {
            DataRow r = controller.Obter(id);
            if (r == null) return;
            tb_id.Text = id.ToString();
            cb_tipo.SelectedValue = Banco.LerTexto(r["tipo"]);
            tb_descricao.Text = Banco.LerTexto(r["descricao"]);
            nud_valor.Value = Math.Min(nud_valor.Maximum, Banco.LerDecimal(r["valor"]));
            cb_cliente.SelectedValue = Banco.LerInt(r["cliente_id"]);
            cb_fornecedor.SelectedValue = Banco.LerInt(r["fornecedor_id"]);
            dtp_vencimento.Value = Banco.LerData(r["vencimento"]) ?? DateTime.Today;
            tb_origem.Text = Banco.LerTexto(r["origem"]);
            string st = Banco.LerTexto(r["status"]);
            tb_situacao.Text = st == "A" ? "Em aberto" : st == "P" ? "Pago/Recebido" : "Cancelado";
            tb_pagamento.Text = Banco.LerData(r["data_pagamento"])?.ToString("dd/MM/yyyy") ?? "";
            tb_observacao.Text = Banco.LerTexto(r["observacao"]);
        }

        protected override void LimparCampos()
        {
            foreach (var tb in new[] { tb_id, tb_descricao, tb_origem, tb_situacao, tb_pagamento, tb_observacao }) tb.Clear();
            if (cb_tipo.Items.Count > 0) cb_tipo.SelectedIndex = 0;
            if (cb_cliente.Items.Count > 0) cb_cliente.SelectedIndex = 0;
            if (cb_fornecedor.Items.Count > 0) cb_fornecedor.SelectedIndex = 0;
            nud_valor.Value = 0;
            dtp_vencimento.Value = DateTime.Today;
            if (tipoAcao == "inclusao") tb_origem.Text = "MANUAL";
        }

        protected override void HabilitarCampos(bool h)
        {
            foreach (Control c in new Control[] { cb_tipo, tb_descricao, nud_valor, cb_cliente, cb_fornecedor, dtp_vencimento, tb_observacao }) c.Enabled = h;
        }

        protected override string BloqueioAlteracao(int id)
        {
            DataRow r = controller.Obter(id);
            return r != null && Banco.LerTexto(r["status"]) != "A" ? "Somente lançamentos em aberto podem ser alterados." : null;
        }

        protected override int Gravar(bool inclusao)
        {
            try
            {
                int id = inclusao ? 0 : int.Parse(tb_id.Text);
                int cli = Ui.ValorInt(cb_cliente), forn = Ui.ValorInt(cb_fornecedor);
                return controller.Gravar(id, Ui.ValorTexto(cb_tipo), tb_descricao.Text, cli > 0 ? cli : (int?)null, forn > 0 ? forn : (int?)null,
                    nud_valor.Value, dtp_vencimento.Value, tb_observacao.Text);
            }
            catch (ApplicationException ex)
            {
                Ui.Aviso(ex.Message);
                return 0;
            }
        }

        protected override bool Excluir(int id)
        {
            try { return controller.Excluir(id); }
            catch (ApplicationException ex) { Ui.Aviso(ex.Message); return false; }
        }

        protected override string DescricaoRegistro(int id) => $"nº {id} ({tb_descricao.Text})";

        private void Acao(Action<int> acao, string pergunta = null)
        {
            int id = IdSelecionado;
            if (id == 0) { Ui.Aviso("Selecione um lançamento."); return; }
            if (pergunta != null && !Ui.Confirmar(pergunta)) return;
            try
            {
                acao(id);
                AtualizarLista(id);
                RecarregarSelecionado();
            }
            catch (ApplicationException ex) { Ui.Aviso(ex.Message); }
            catch (Exception ex) { Ui.Erro("Erro: " + ex.Message); }
        }

        private void Baixar()
        {
            int id = IdSelecionado;
            if (id == 0) { Ui.Aviso("Selecione um lançamento."); return; }
            var d = new F_Dialogo("Baixar lançamento");
            d.Texto($"{tb_descricao.Text}\nValor: {Ui.Moeda(nud_valor.Value)}");
            var data = d.Data("Data do pagamento/recebimento", DateTime.Today);
            if (d.ShowDialog(this) != DialogResult.OK) return;
            Acao(i => controller.Baixar(i, data.Value));
        }

        private void Estornar() => Acao(controller.Estornar, "Estornar o pagamento/recebimento deste lançamento? Ele volta a ficar em aberto.");

        private void CancelarLancamento() => Acao(controller.Cancelar, "Cancelar este lançamento?");
    }
}
