using Biblion.DAL;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace Biblion.Apresentacao
{
    /// <summary>Exemplares (cópias físicas) dos livros.</summary>
    public class F_Exemplares : F_CadastroBase
    {
        private readonly ExemplarController controller = new ExemplarController();
        private readonly TextBox tb_id, tb_codigo, tb_observacao;
        private readonly ComboBox cb_livro, cb_situacao;
        private readonly DateTimePicker dtp_aquisicao;
        private readonly Button btn_sugerir;
        private DataTable livros;

        public F_Exemplares()
        {
            Text = "Exemplares dos Livros";
            tb_id = CampoId();
            cb_livro = Campo("Livro", NovoCombo(), 90, 8, 480);
            tb_codigo = Campo("Código do exemplar", new TextBox(), 576, 8, 160);
            btn_sugerir = new Button { Text = "Sugerir", Location = new System.Drawing.Point(740, 23), Width = 70, Enabled = false };
            btn_sugerir.Click += (s, e) => { if (Ui.ValorInt(cb_livro) > 0) tb_codigo.Text = controller.SugerirCodigo(Ui.ValorInt(cb_livro)); };
            pnl_campos.Controls.Add(btn_sugerir);
            cb_situacao = Campo("Situação", NovoCombo(), 816, 8, 120);
            dtp_aquisicao = Campo("Data de aquisição", new DateTimePicker { Format = DateTimePickerFormat.Short }, 14, 52, 130);
            tb_observacao = Campo("Observação (estado de conservação, localização na estante...)", new TextBox(), 150, 52, 786);

            AdicionarBotao("Gerar vários", Properties.Resources.funcoes, GerarVarios);
        }

        protected override string RotuloFiltro => "Livro/Cód.:";
        protected override Control PrimeiroCampo => cb_livro;
        protected override Dictionary<string, string> OpcoesFiltroStatus() =>
            Ui.Opcoes("T", "Todas", "D", "Disponível", "E", "Emprestado", "M", "Manutenção", "B", "Baixado");

        protected override void PrepararTela()
        {
            livros = Banco.Consultar("SELECT id, titulo FROM tblivros ORDER BY titulo");
            Ui.PreencherCombo(cb_livro, livros, "id", "titulo", "(selecione)");
            Ui.PreencherCombo(cb_situacao, Ui.Opcoes("D", "Disponível", "M", "Manutenção", "B", "Baixado", "E", "Emprestado"));
        }

        protected override DataTable Listar(string termo, string status) => controller.Listar(termo, status);

        protected override void CarregarRegistro(int id)
        {
            DataRow r = controller.Obter(id);
            if (r == null) return;
            tb_id.Text = id.ToString();
            cb_livro.SelectedValue = Banco.LerInt(r["livro_id"]);
            tb_codigo.Text = Banco.LerTexto(r["codigo"]);
            cb_situacao.SelectedValue = Banco.LerTexto(r["situacao"]);
            dtp_aquisicao.Value = Banco.LerData(r["data_aquisicao"]) ?? DateTime.Today;
            tb_observacao.Text = Banco.LerTexto(r["observacao"]);
        }

        protected override void LimparCampos()
        {
            tb_id.Clear();
            tb_codigo.Clear();
            tb_observacao.Clear();
            if (cb_livro.Items.Count > 0) cb_livro.SelectedIndex = 0;
            if (cb_situacao.Items.Count > 0) cb_situacao.SelectedIndex = 0;
            dtp_aquisicao.Value = DateTime.Today;
        }

        protected override void HabilitarCampos(bool h)
        {
            foreach (Control c in new Control[] { cb_livro, tb_codigo, btn_sugerir, cb_situacao, dtp_aquisicao, tb_observacao }) c.Enabled = h;
        }

        protected override string BloqueioAlteracao(int id)
        {
            DataRow r = controller.Obter(id);
            return r != null && Banco.LerTexto(r["situacao"]) == "E"
                ? "Este exemplar está emprestado. Registre a devolução no módulo de Empréstimos antes de alterá-lo."
                : null;
        }

        protected override int Gravar(bool inclusao)
        {
            try
            {
                int id = inclusao ? 0 : int.Parse(tb_id.Text);
                if (inclusao && tb_codigo.Text.Trim() == "" && Ui.ValorInt(cb_livro) > 0)
                    tb_codigo.Text = controller.SugerirCodigo(Ui.ValorInt(cb_livro));
                return controller.Gravar(id, Ui.ValorInt(cb_livro), tb_codigo.Text, Ui.ValorTexto(cb_situacao), dtp_aquisicao.Value, tb_observacao.Text);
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

        protected override string DescricaoRegistro(int id) => tb_codigo.Text;

        private void GerarVarios()
        {
            var d = new F_Dialogo("Gerar exemplares");
            d.Texto("Cria vários exemplares de um livro de uma só vez, com códigos automáticos.");
            var cbLivro = d.Combo("Livro", livros.AsEnumerable().Select(r => new KeyValuePair<int, string>(Convert.ToInt32(r["id"]), r["titulo"].ToString())));
            var qtd = d.Numero("Quantidade de exemplares", 1, 1, 500);
            if (d.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                int ultimo = controller.GerarExemplares(Ui.ValorInt(cbLivro), (int)qtd.Value);
                AtualizarLista(ultimo);
                Ui.Info($"{qtd.Value} exemplar(es) gerado(s) com sucesso!");
            }
            catch (Exception ex)
            {
                Ui.Erro("Erro ao gerar exemplares: " + ex.Message);
            }
        }
    }
}
