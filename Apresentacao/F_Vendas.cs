using Biblion.DAL;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;

namespace Biblion.Apresentacao
{
    /// <summary>Vendas de livros (PDV): itens, desconto, forma de pagamento, baixa de estoque e recibo.</summary>
    public class F_Vendas : F_CadastroBase
    {
        private readonly VendaController controller = new VendaController();
        private readonly TextBox tb_id, tb_data, tb_situacao, tb_observacao;
        private readonly ComboBox cb_cliente, cb_pagamento, cb_livro;
        private readonly DateTimePicker dtp_vencimento;
        private readonly NumericUpDown nud_qtd, nud_valor, nud_desconto;
        private readonly Button btn_adicionar, btn_remover;
        private readonly DataGridView dgv_itens;
        private readonly Label lb_subtotal, lb_total;
        private readonly BindingList<VendaItem> itens = new BindingList<VendaItem>();
        private DataTable livros;

        public F_Vendas()
        {
            Text = "Vendas (PDV)";
            PermiteAlterar = false;
            PermiteExcluir = false;

            tb_id = CampoId();
            tb_data = Campo("Data", new TextBox { ReadOnly = true }, 90, 8, 120);
            cb_cliente = Campo("Cliente (opcional, obrigatório a prazo)", NovoCombo(), 216, 8, 330);
            cb_pagamento = Campo("Forma de pagamento", NovoCombo(), 552, 8, 160);
            dtp_vencimento = Campo("Vencimento (a prazo)", new DateTimePicker { Format = DateTimePickerFormat.Short }, 718, 8, 120);
            tb_situacao = Campo("Status", new TextBox { ReadOnly = true }, 844, 8, 92);
            tb_data.Enabled = tb_situacao.Enabled = true;

            cb_livro = Campo("Livro", NovoCombo(), 14, 52, 530);
            nud_qtd = Campo("Qtd", new NumericUpDown { Minimum = 1, Maximum = 10000, Value = 1 }, 550, 52, 70);
            nud_valor = Campo("Valor unit. (R$)", new NumericUpDown { Maximum = 100000, DecimalPlaces = 2, ThousandsSeparator = true }, 626, 52, 110);
            btn_adicionar = new Button { Text = "Adicionar", Location = new Point(742, 67), Size = new Size(94, 25), Enabled = false };
            btn_remover = new Button { Text = "Remover", Location = new Point(842, 67), Size = new Size(94, 25), Enabled = false };
            pnl_campos.Controls.Add(btn_adicionar);
            pnl_campos.Controls.Add(btn_remover);

            dgv_itens = Ui.NovaGrid();
            dgv_itens.Dock = DockStyle.None;
            dgv_itens.Location = new Point(14, 100);
            dgv_itens.Size = new Size(922, 200);
            dgv_itens.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            dgv_itens.AutoGenerateColumns = false;
            dgv_itens.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Titulo", HeaderText = "Livro", FillWeight = 300 });
            dgv_itens.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Quantidade", HeaderText = "Qtd", FillWeight = 40 });
            dgv_itens.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ValorUnitario", HeaderText = "Valor unit.", FillWeight = 60, DefaultCellStyle = { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
            dgv_itens.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Total", HeaderText = "Total", FillWeight = 60, DefaultCellStyle = { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
            dgv_itens.DataSource = itens;
            pnl_campos.Controls.Add(dgv_itens);

            var ancoraBaixo = AnchorStyles.Bottom | AnchorStyles.Left;
            pnl_campos.Controls.Add(new Label { Text = "Observação", AutoSize = true, Location = new Point(11, 306), Anchor = ancoraBaixo });
            tb_observacao = new TextBox { Location = new Point(14, 322), Width = 500, Enabled = false, Anchor = ancoraBaixo };
            pnl_campos.Controls.Add(tb_observacao);
            pnl_campos.Controls.Add(new Label { Text = "Desconto (R$)", AutoSize = true, Location = new Point(527, 306), Anchor = ancoraBaixo });
            nud_desconto = new NumericUpDown { Location = new Point(530, 322), Width = 100, Maximum = 1000000, DecimalPlaces = 2, Enabled = false, Anchor = ancoraBaixo };
            pnl_campos.Controls.Add(nud_desconto);
            lb_subtotal = new Label { AutoSize = true, Location = new Point(650, 308), Anchor = ancoraBaixo };
            lb_total = new Label { AutoSize = true, Location = new Point(650, 326), Font = new Font(Font.FontFamily, 12f, FontStyle.Bold), ForeColor = Color.DarkGreen, Anchor = ancoraBaixo };
            pnl_campos.Controls.Add(lb_subtotal);
            pnl_campos.Controls.Add(lb_total);

            cb_livro.SelectedValueChanged += (s, e) => SugerirPreco();
            btn_adicionar.Click += (s, e) => AdicionarItem();
            btn_remover.Click += (s, e) => { if (dgv_itens.CurrentRow?.DataBoundItem is VendaItem i) itens.Remove(i); };
            itens.ListChanged += (s, e) => AtualizarTotais();
            nud_desconto.ValueChanged += (s, e) => AtualizarTotais();
            cb_pagamento.SelectedValueChanged += (s, e) => dtp_vencimento.Enabled = tipoAcao == "inclusao" && Ui.ValorTexto(cb_pagamento) == "A prazo";

            AdicionarBotao("Cancelar venda", Properties.Resources.delete_remove_page_document_16678, CancelarVenda);
            AdicionarBotao("Recibo", Properties.Resources.funcoes, Recibo);
        }

        protected override string RotuloFiltro => "Cliente/Nº:";
        protected override Control PrimeiroCampo => cb_livro;
        protected override Dictionary<string, string> OpcoesFiltroStatus() => Ui.Opcoes("F", "Finalizadas", "C", "Canceladas", "T", "Todas");

        protected override void PrepararTela()
        {
            Ui.PreencherCombo(cb_cliente, Banco.Consultar("SELECT id, nome FROM tbcliente ORDER BY nome"), "id", "nome", "(consumidor)");
            Ui.PreencherCombo(cb_pagamento, VendaController.FormasPagamento.Select(f => new KeyValuePair<string, string>(f, f)));
            CarregarLivros();
        }

        private void CarregarLivros()
        {
            livros = controller.ListarLivrosParaVenda();
            Ui.PreencherCombo(cb_livro, livros, "id", "descricao", "(selecione o livro)");
        }

        protected override DataTable Listar(string termo, string status) => controller.Listar(termo, status);

        private void SugerirPreco()
        {
            int id = Ui.ValorInt(cb_livro);
            if (id <= 0 || livros == null || tipoAcao != "inclusao") return;
            DataRow r = livros.AsEnumerable().FirstOrDefault(x => Convert.ToInt32(x["id"]) == id);
            if (r != null) nud_valor.Value = Math.Min(nud_valor.Maximum, Banco.LerDecimal(r["preco"]));
        }

        private void AdicionarItem()
        {
            int id = Ui.ValorInt(cb_livro);
            if (id <= 0) { Ui.Aviso("Selecione o livro."); return; }
            string titulo = livros.AsEnumerable().First(x => Convert.ToInt32(x["id"]) == id)["descricao"].ToString();
            int p = titulo.LastIndexOf(" (estoque:");
            if (p > 0) titulo = titulo.Substring(0, p);

            var existente = itens.FirstOrDefault(i => i.LivroId == id && i.ValorUnitario == nud_valor.Value);
            if (existente != null)
            {
                existente.Quantidade += (int)nud_qtd.Value;
                itens.ResetBindings();
            }
            else
            {
                itens.Add(new VendaItem { LivroId = id, Titulo = titulo, Quantidade = (int)nud_qtd.Value, ValorUnitario = nud_valor.Value });
            }
            nud_qtd.Value = 1;
            cb_livro.SelectedIndex = 0;
            cb_livro.Focus();
        }

        private void AtualizarTotais()
        {
            decimal subtotal = itens.Sum(i => i.Total);
            decimal desconto = Math.Min(nud_desconto.Value, subtotal);
            lb_subtotal.Text = $"Subtotal: {Ui.Moeda(subtotal)}   Desconto: {Ui.Moeda(desconto)}";
            lb_total.Text = "TOTAL: " + Ui.Moeda(subtotal - desconto);
        }

        protected override void CarregarRegistro(int id)
        {
            DataRow v = controller.Obter(id);
            if (v == null) return;
            tb_id.Text = id.ToString();
            tb_data.Text = (Banco.LerData(v["data"]) ?? DateTime.Today).ToString("dd/MM/yyyy HH:mm");
            cb_cliente.SelectedValue = Banco.LerInt(v["cliente_id"]);
            cb_pagamento.SelectedValue = Banco.LerTexto(v["forma_pagamento"]);
            tb_situacao.Text = Banco.LerTexto(v["status"]) == "F" ? "Finalizada" : "Cancelada";
            tb_observacao.Text = Banco.LerTexto(v["observacao"]);
            itens.Clear();
            foreach (var i in controller.ObterItens(id)) itens.Add(i);
            nud_desconto.Value = Math.Min(nud_desconto.Maximum, Banco.LerDecimal(v["desconto"]));
            AtualizarTotais();
        }

        protected override void LimparCampos()
        {
            if (tipoAcao == "inclusao") CarregarLivros(); // saldos atualizados
            foreach (var tb in new[] { tb_id, tb_situacao, tb_observacao }) tb.Clear();
            tb_data.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            if (cb_cliente.Items.Count > 0) cb_cliente.SelectedIndex = 0;
            if (cb_pagamento.Items.Count > 0) cb_pagamento.SelectedIndex = 0;
            if (cb_livro.Items.Count > 0) cb_livro.SelectedIndex = 0;
            dtp_vencimento.Value = DateTime.Today.AddDays(30);
            nud_qtd.Value = 1;
            nud_valor.Value = 0;
            nud_desconto.Value = 0;
            itens.Clear();
            AtualizarTotais();
        }

        protected override void HabilitarCampos(bool h)
        {
            foreach (Control c in new Control[] { cb_cliente, cb_pagamento, cb_livro, nud_qtd, nud_valor, btn_adicionar, btn_remover, nud_desconto, tb_observacao }) c.Enabled = h;
            dtp_vencimento.Enabled = h && Ui.ValorTexto(cb_pagamento) == "A prazo";
        }

        protected override int Gravar(bool inclusao)
        {
            try
            {
                int cli = Ui.ValorInt(cb_cliente);
                decimal total = itens.Sum(i => i.Total) - nud_desconto.Value;
                if (itens.Count > 0 && !Ui.Confirmar($"Finalizar a venda no valor de {Ui.Moeda(total)} ({cb_pagamento.Text})?")) return 0;
                int id = controller.Finalizar(cli > 0 ? cli : (int?)null, Ui.ValorTexto(cb_pagamento), nud_desconto.Value, itens.ToList(),
                    dtp_vencimento.Value, tb_observacao.Text);
                if (Ui.Confirmar("Venda finalizada! Deseja imprimir o recibo?")) ImprimirRecibo(id);
                return id;
            }
            catch (ApplicationException ex)
            {
                Ui.Aviso(ex.Message);
                return 0;
            }
        }

        private void CancelarVenda()
        {
            int id = IdSelecionado;
            if (id == 0) { Ui.Aviso("Selecione uma venda."); return; }
            var d = new F_Dialogo("Cancelar venda nº " + id);
            d.Texto("Os livros voltam para o estoque e a conta a receber (se houver) é cancelada.");
            var motivo = d.CampoTexto("Motivo do cancelamento", "", true);
            if (d.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                controller.Cancelar(id, motivo.Text.Trim());
                AtualizarLista(id);
                RecarregarSelecionado();
                Ui.Info("Venda cancelada.");
            }
            catch (ApplicationException ex) { Ui.Aviso(ex.Message); }
            catch (Exception ex) { Ui.Erro("Erro ao cancelar: " + ex.Message); }
        }

        private void Recibo()
        {
            int id = IdSelecionado;
            if (id == 0) { Ui.Aviso("Selecione uma venda."); return; }
            ImprimirRecibo(id);
        }

        /// <summary>Texto do recibo (também usado nos testes).</summary>
        public static string TextoRecibo(VendaController vc, int id)
        {
            DataRow v = vc.Obter(id);
            if (v == null) return "";
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("BIBLION - LIVRARIA E BIBLIOTECA");
            sb.AppendLine("RECIBO DE VENDA Nº " + id);
            sb.AppendLine("Data: " + (Banco.LerData(v["data"]) ?? DateTime.Today).ToString("dd/MM/yyyy HH:mm"));
            sb.AppendLine("Cliente: " + (Banco.LerTexto(v["cliente_nome"]) == "" ? "Consumidor" : Banco.LerTexto(v["cliente_nome"])));
            if (Banco.LerTexto(v["status"]) == "C") sb.AppendLine("*** VENDA CANCELADA ***");
            sb.AppendLine(new string('-', 60));
            foreach (var i in vc.ObterItens(id))
            {
                string t = i.Titulo.Length > 34 ? i.Titulo.Substring(0, 34) : i.Titulo;
                sb.AppendLine($"{t,-34} {i.Quantidade,4} x {i.ValorUnitario,8:N2} {i.Total,10:N2}");
            }
            sb.AppendLine(new string('-', 60));
            sb.AppendLine($"{"Subtotal:",-48}{Banco.LerDecimal(v["subtotal"]),12:N2}");
            sb.AppendLine($"{"Desconto:",-48}{Banco.LerDecimal(v["desconto"]),12:N2}");
            sb.AppendLine($"{"TOTAL:",-48}{Banco.LerDecimal(v["total"]),12:N2}");
            sb.AppendLine("Pagamento: " + Banco.LerTexto(v["forma_pagamento"]));
            sb.AppendLine();
            sb.AppendLine("Atendente: " + Banco.LerTexto(v["usuario"]));
            sb.AppendLine("Obrigado pela preferência!");
            return sb.ToString();
        }

        private void ImprimirRecibo(int id)
        {
            string texto = TextoRecibo(controller, id);
            var doc = new PrintDocument { DocumentName = "Recibo " + id };
            doc.PrintPage += (s, e) =>
            {
                using (var fonte = new Font("Consolas", 10))
                    e.Graphics.DrawString(texto, fonte, Brushes.Black, e.MarginBounds.Left, e.MarginBounds.Top);
            };
            using (var preview = new PrintPreviewDialog { Document = doc, Width = 800, Height = 700, StartPosition = FormStartPosition.CenterParent })
            {
                preview.ShowDialog(this);
            }
        }
    }
}
