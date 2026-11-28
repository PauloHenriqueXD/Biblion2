using Biblion.DAL;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Biblion.Apresentacao
{
    /// <summary>Reservas de livros (fila de espera para quando um exemplar for devolvido).</summary>
    public class F_Reservas : F_CadastroBase
    {
        private readonly ReservaController controller = new ReservaController();
        private readonly TextBox tb_id, tb_observacao;
        private readonly ComboBox cb_cliente, cb_livro, cb_status;
        private readonly DateTimePicker dtp_data;
        private readonly Label lb_info;

        public F_Reservas()
        {
            Text = "Reservas de Livros";
            tb_id = CampoId();
            cb_cliente = Campo("Cliente", NovoCombo(), 90, 8, 400);
            cb_livro = Campo("Livro", NovoCombo(), 496, 8, 440);
            dtp_data = Campo("Data da reserva", new DateTimePicker { Format = DateTimePickerFormat.Short }, 14, 52, 130);
            cb_status = Campo("Status", NovoCombo(), 150, 52, 200);
            tb_observacao = Campo("Observação", new TextBox(), 356, 52, 580);
            lb_info = new Label { AutoSize = true, Location = new Point(11, 100), ForeColor = Color.DarkBlue };
            pnl_campos.Controls.Add(lb_info);
            cb_livro.SelectedValueChanged += (s, e) => MostrarDisponibilidade();

            AdicionarBotao("Cancelar reserva", Properties.Resources.delete_remove_page_document_16678, CancelarReserva);
        }

        protected override string RotuloFiltro => "Cliente/Livro:";
        protected override Control PrimeiroCampo => cb_cliente;
        protected override Dictionary<string, string> OpcoesFiltroStatus() =>
            Ui.Opcoes("AD", "Ativas", "A", "Aguardando", "D", "Disponível p/ retirada", "C", "Concluídas", "X", "Canceladas", "T", "Todas");

        protected override void PrepararTela()
        {
            Ui.PreencherCombo(cb_cliente, Banco.Consultar("SELECT id, nome FROM tbcliente ORDER BY nome"), "id", "nome", "(selecione)");
            Ui.PreencherCombo(cb_livro, Banco.Consultar("SELECT id, titulo FROM tblivros ORDER BY titulo"), "id", "titulo", "(selecione)");
            Ui.PreencherCombo(cb_status, Ui.Opcoes("A", "Aguardando", "D", "Disponível p/ retirada", "C", "Concluída", "X", "Cancelada"));
        }

        protected override DataTable Listar(string termo, string status) => controller.Listar(termo, status);

        protected override void AjustarGrid(DataGridView dgv)
        {
            foreach (DataGridViewRow row in dgv.Rows)
            {
                if (row.Cells["Status"].Value?.ToString()?.StartsWith("DISPON") == true) row.DefaultCellStyle.ForeColor = Color.DarkGreen;
            }
        }

        private void MostrarDisponibilidade()
        {
            int livro = Ui.ValorInt(cb_livro);
            if (livro <= 0) { lb_info.Text = ""; return; }
            int disp = Convert.ToInt32(Banco.Escalar("SELECT COUNT(*) FROM tbexemplares WHERE livro_id = @l AND situacao = 'D'", "@l", livro));
            int fila = Convert.ToInt32(Banco.Escalar("SELECT COUNT(*) FROM tbreservas WHERE livro_id = @l AND status = 'A'", "@l", livro));
            lb_info.Text = $"Exemplares disponíveis agora: {disp}   |   Pessoas aguardando na fila: {fila}";
        }

        protected override void CarregarRegistro(int id)
        {
            DataRow r = controller.Obter(id);
            if (r == null) return;
            tb_id.Text = id.ToString();
            cb_cliente.SelectedValue = Banco.LerInt(r["cliente_id"]);
            cb_livro.SelectedValue = Banco.LerInt(r["livro_id"]);
            dtp_data.Value = Banco.LerData(r["data_reserva"]) ?? DateTime.Today;
            cb_status.SelectedValue = Banco.LerTexto(r["status"]);
            tb_observacao.Text = Banco.LerTexto(r["observacao"]);
        }

        protected override void LimparCampos()
        {
            tb_id.Clear();
            tb_observacao.Clear();
            if (cb_cliente.Items.Count > 0) cb_cliente.SelectedIndex = 0;
            if (cb_livro.Items.Count > 0) cb_livro.SelectedIndex = 0;
            if (cb_status.Items.Count > 0) cb_status.SelectedIndex = 0;
            dtp_data.Value = DateTime.Today;
            lb_info.Text = "";
        }

        protected override void HabilitarCampos(bool h)
        {
            foreach (Control c in new Control[] { cb_cliente, cb_livro, dtp_data, cb_status, tb_observacao }) c.Enabled = h;
        }

        protected override int Gravar(bool inclusao)
        {
            try
            {
                int id = inclusao ? 0 : int.Parse(tb_id.Text);
                int livro = Ui.ValorInt(cb_livro);
                if (inclusao && livro > 0)
                {
                    int disp = Convert.ToInt32(Banco.Escalar("SELECT COUNT(*) FROM tbexemplares WHERE livro_id = @l AND situacao = 'D'", "@l", livro));
                    if (disp > 0 && !Ui.Confirmar($"Há {disp} exemplar(es) disponível(is) deste livro agora; o cliente pode fazer o empréstimo direto.\n\nDeseja registrar a reserva mesmo assim?"))
                        return 0;
                }
                return controller.Gravar(id, Ui.ValorInt(cb_cliente), livro, dtp_data.Value, Ui.ValorTexto(cb_status), tb_observacao.Text);
            }
            catch (ApplicationException ex)
            {
                Ui.Aviso(ex.Message);
                return 0;
            }
        }

        protected override bool Excluir(int id) => controller.Excluir(id);

        protected override string DescricaoRegistro(int id) => $"nº {id} ({cb_livro.Text})";

        private void CancelarReserva()
        {
            int id = IdSelecionado;
            if (id == 0) { Ui.Aviso("Selecione uma reserva."); return; }
            DataRow r = controller.Obter(id);
            string status = Banco.LerTexto(r?["status"]);
            if (status != "A" && status != "D") { Ui.Aviso("Somente reservas ativas podem ser canceladas."); return; }
            if (!Ui.Confirmar("Cancelar esta reserva?")) return;

            controller.Gravar(id, Banco.LerInt(r["cliente_id"]), Banco.LerInt(r["livro_id"]), Banco.LerData(r["data_reserva"]) ?? DateTime.Today, "X", Banco.LerTexto(r["observacao"]));
            AtualizarLista(id);
            RecarregarSelecionado();
        }
    }
}
