using Biblion.DAL;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Biblion.Apresentacao
{
    /// <summary>Empréstimos, renovações e devoluções (com multa por atraso).</summary>
    public class F_Emprestimos : F_CadastroBase
    {
        private readonly EmprestimoController controller = new EmprestimoController();
        private readonly TextBox tb_id, tb_situacao, tb_devolucao, tb_renovacoes, tb_multa, tb_observacao;
        private readonly ComboBox cb_cliente, cb_exemplar;
        private readonly DateTimePicker dtp_emprestimo, dtp_prevista;
        private readonly Label lb_aviso;
        private bool exemplaresTodos;

        public F_Emprestimos()
        {
            Text = "Empréstimos e Devoluções";
            PermiteAlterar = false;

            tb_id = CampoId();
            cb_cliente = Campo("Cliente", NovoCombo(), 90, 8, 400);
            cb_exemplar = Campo("Exemplar", NovoCombo(), 496, 8, 440);
            dtp_emprestimo = Campo("Data do empréstimo", new DateTimePicker { Format = DateTimePickerFormat.Short }, 14, 52, 130);
            dtp_prevista = Campo("Devolução prevista", new DateTimePicker { Format = DateTimePickerFormat.Short }, 150, 52, 130);
            tb_devolucao = Campo("Devolvido em", new TextBox { ReadOnly = true }, 286, 52, 110);
            tb_renovacoes = Campo("Renovações", new TextBox { ReadOnly = true }, 402, 52, 90);
            tb_multa = Campo("Multa (R$)", new TextBox { ReadOnly = true }, 498, 52, 110);
            tb_situacao = Campo("Situação", new TextBox { ReadOnly = true }, 614, 52, 150);
            tb_observacao = Campo("Observação", new TextBox(), 14, 96, 922);
            lb_aviso = new Label { AutoSize = true, Location = new Point(11, 145), ForeColor = Color.Firebrick, Font = new Font(Font, FontStyle.Bold) };
            pnl_campos.Controls.Add(lb_aviso);

            dtp_emprestimo.ValueChanged += (s, e) =>
            {
                if (tipoAcao == "inclusao") dtp_prevista.Value = EmprestimoController.DataPrevista(dtp_emprestimo.Value);
            };
            cb_cliente.SelectedValueChanged += (s, e) => MostrarPendencia();
            cb_exemplar.SelectedValueChanged += (s, e) => MostrarPendencia();

            AdicionarBotao("Devolver", Properties.Resources.funcoes, Devolver);
            AdicionarBotao("Renovar", Properties.Resources.funcoes2, Renovar);
        }

        protected override string RotuloFiltro => "Cliente/Livro:";
        protected override Control PrimeiroCampo => cb_cliente;
        protected override Dictionary<string, string> OpcoesFiltroStatus() =>
            Ui.Opcoes("A", "Em aberto", "T", "Atrasados", "D", "Devolvidos", "*", "Todos");

        protected override void PrepararTela()
        {
            Ui.PreencherCombo(cb_cliente, controller.ListarClientesAtivos(), "id", "nome", "(selecione)");
            CarregarExemplares(true);
        }

        private void CarregarExemplares(bool todos)
        {
            if (todos == exemplaresTodos && cb_exemplar.DataSource != null) return;
            var tabela = todos ? controller.ListarTodosExemplares() : new ExemplarController().ListarDisponiveis();
            Ui.PreencherCombo(cb_exemplar, tabela, "id", "descricao", "(selecione)");
            exemplaresTodos = todos;
        }

        protected override DataTable Listar(string termo, string status) => controller.Listar(termo, status);

        protected override void AjustarGrid(DataGridView dgv)
        {
            foreach (DataGridViewRow row in dgv.Rows)
            {
                if (row.Cells["Situação"].Value?.ToString() == "ATRASADO") row.DefaultCellStyle.ForeColor = Color.Firebrick;
            }
        }

        protected override void CarregarRegistro(int id)
        {
            DataRow r = controller.Obter(id);
            if (r == null) return;
            CarregarExemplares(true);
            int clienteId = Banco.LerInt(r["cliente_id"]);
            if (!ComboContem(cb_cliente, clienteId))
                Ui.PreencherCombo(cb_cliente, Banco.Consultar("SELECT id, nome FROM tbcliente ORDER BY nome"), "id", "nome", "(selecione)");

            tb_id.Text = id.ToString();
            cb_cliente.SelectedValue = clienteId;
            cb_exemplar.SelectedValue = Banco.LerInt(r["exemplar_id"]);
            dtp_emprestimo.Value = Banco.LerData(r["data_emprestimo"]) ?? DateTime.Today;
            dtp_prevista.Value = Banco.LerData(r["data_prevista"]) ?? DateTime.Today;
            DateTime? dev = Banco.LerData(r["data_devolucao"]);
            tb_devolucao.Text = dev?.ToString("dd/MM/yyyy") ?? "";
            tb_renovacoes.Text = Banco.LerInt(r["renovacoes"]).ToString();
            tb_multa.Text = Banco.LerDecimal(r["multa"]).ToString("N2");
            bool aberto = Banco.LerTexto(r["status"]) == "A";
            tb_situacao.Text = !aberto ? "Devolvido" : dtp_prevista.Value.Date < DateTime.Today ? "ATRASADO" : "Aberto";
            tb_observacao.Text = Banco.LerTexto(r["observacao"]);

            if (aberto && dtp_prevista.Value.Date < DateTime.Today)
            {
                int dias = EmprestimoController.DiasAtraso(dtp_prevista.Value, DateTime.Today);
                lb_aviso.Text = $"Em atraso há {dias} dia(s). Multa se devolvido hoje: {Ui.Moeda(EmprestimoController.CalcularMulta(dtp_prevista.Value, DateTime.Today))}";
            }
            else lb_aviso.Text = "";
        }

        private static bool ComboContem(ComboBox cb, int id)
        {
            foreach (var item in (BindingSource)cb.DataSource)
                if (item is KeyValuePair<int, string> kv && kv.Key == id) return true;
            return false;
        }

        protected override void LimparCampos()
        {
            if (tipoAcao == "inclusao")
            {
                Ui.PreencherCombo(cb_cliente, controller.ListarClientesAtivos(), "id", "nome", "(selecione)");
                CarregarExemplares(false);
            }
            foreach (var tb in new[] { tb_id, tb_devolucao, tb_renovacoes, tb_multa, tb_situacao, tb_observacao }) tb.Clear();
            if (cb_cliente.Items.Count > 0) cb_cliente.SelectedIndex = 0;
            if (cb_exemplar.Items.Count > 0) cb_exemplar.SelectedIndex = 0;
            dtp_emprestimo.Value = DateTime.Today;
            dtp_prevista.Value = EmprestimoController.DataPrevista(DateTime.Today);
            lb_aviso.Text = "";
        }

        protected override void HabilitarCampos(bool h)
        {
            foreach (Control c in new Control[] { cb_cliente, cb_exemplar, dtp_emprestimo, dtp_prevista, tb_observacao }) c.Enabled = h;
        }

        private void MostrarPendencia()
        {
            if (tipoAcao != "inclusao") return;
            int cliente = Ui.ValorInt(cb_cliente), exemplar = Ui.ValorInt(cb_exemplar);
            var avisos = new List<string>();
            if (cliente > 0)
            {
                string p = controller.PendenciaCliente(cliente);
                if (p != null) avisos.Add(p);
            }
            if (cliente > 0 && exemplar > 0)
            {
                string r = controller.AvisoReserva(cliente, exemplar);
                if (r != null) avisos.Add(r);
            }
            lb_aviso.Text = string.Join("  ", avisos);
        }

        protected override int Gravar(bool inclusao)
        {
            try
            {
                int cliente = Ui.ValorInt(cb_cliente), exemplar = Ui.ValorInt(cb_exemplar);
                if (cliente > 0 && exemplar > 0)
                {
                    string reserva = controller.AvisoReserva(cliente, exemplar);
                    if (reserva != null && !Ui.Confirmar(reserva + "\n\nDeseja emprestar mesmo assim?")) return 0;
                }
                return controller.Emprestar(cliente, exemplar, dtp_emprestimo.Value, dtp_prevista.Value, tb_observacao.Text);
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

        protected override string DescricaoRegistro(int id) => $"nº {id} ({cb_exemplar.Text})";

        private void Devolver()
        {
            int id = IdSelecionado;
            if (id == 0) { Ui.Aviso("Selecione um empréstimo."); return; }
            DataRow r = controller.Obter(id);
            if (r == null || Banco.LerTexto(r["status"]) != "A") { Ui.Aviso("Este empréstimo já foi devolvido."); return; }

            DateTime prevista = Banco.LerData(r["data_prevista"]).Value;
            var d = new F_Dialogo("Registrar devolução");
            d.Texto($"Empréstimo nº {id} - {cb_exemplar.Text}\nCliente: {cb_cliente.Text}\nPrevisto para: {prevista:dd/MM/yyyy}");
            var data = d.Data("Data da devolução", DateTime.Today);
            var danificado = d.Opcao("Exemplar devolvido danificado (vai para manutenção)", false);
            void AtualizaMulta()
            {
                decimal m = EmprestimoController.CalcularMulta(prevista, data.Value);
                d.Text = m > 0 ? $"Registrar devolução - multa de {Ui.Moeda(m)}" : "Registrar devolução - sem atraso";
            }
            data.ValueChanged += (s, e) => AtualizaMulta();
            AtualizaMulta();
            if (d.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                string msg = controller.Devolver(id, data.Value, danificado.Checked);
                AtualizarLista(id);
                RecarregarSelecionado();
                Ui.Info(msg);
            }
            catch (ApplicationException ex) { Ui.Aviso(ex.Message); }
            catch (Exception ex) { Ui.Erro("Erro ao registrar a devolução: " + ex.Message); }
        }

        private void Renovar()
        {
            int id = IdSelecionado;
            if (id == 0) { Ui.Aviso("Selecione um empréstimo."); return; }
            try
            {
                DateTime nova = controller.Renovar(id);
                AtualizarLista(id);
                RecarregarSelecionado();
                Ui.Info("Empréstimo renovado! Nova data de devolução: " + nova.ToString("dd/MM/yyyy"));
            }
            catch (ApplicationException ex) { Ui.Aviso(ex.Message); }
            catch (Exception ex) { Ui.Erro("Erro ao renovar: " + ex.Message); }
        }
    }
}
