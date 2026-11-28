using Biblion.DAL;
using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;

namespace Biblion.Apresentacao
{
    /// <summary>Cadastro de fornecedores / editoras.</summary>
    public class F_Fornecedores : F_CadastroBase
    {
        private readonly FornecedorController controller = new FornecedorController();
        private readonly TextBox tb_id, tb_nome, tb_documento, tb_email, tb_telefone, tb_contato, tb_cidade, tb_observacao;
        private readonly ComboBox cb_status;

        public F_Fornecedores()
        {
            Text = "Gestão de Fornecedores / Editoras";
            tb_id = CampoId();
            tb_nome = Campo("Nome / Razão social", new TextBox(), 90, 8, 500);
            tb_documento = Campo("CNPJ / CPF", new TextBox(), 596, 8, 180);
            cb_status = Campo("Status", NovoCombo(), 782, 8, 150);
            tb_email = Campo("E-mail", new TextBox(), 14, 52, 300);
            tb_telefone = Campo("Telefone", new TextBox(), 320, 52, 150);
            tb_contato = Campo("Pessoa de contato", new TextBox(), 476, 52, 230);
            tb_cidade = Campo("Cidade", new TextBox(), 712, 52, 220);
            tb_observacao = Campo("Observação", new TextBox { Multiline = true, Height = 80 }, 14, 96, 918);
        }

        protected override string RotuloFiltro => "Nome:";
        protected override Control PrimeiroCampo => tb_nome;
        protected override Dictionary<string, string> OpcoesFiltroStatus() => Ui.Opcoes("T", "Todos", "A", "Ativo", "I", "Inativo");

        protected override void PrepararTela()
        {
            Ui.PreencherCombo(cb_status, Ui.Opcoes("A", "Ativo", "I", "Inativo"));
        }

        protected override DataTable Listar(string termo, string status) => controller.Listar(termo, status);

        protected override void CarregarRegistro(int id)
        {
            DataRow r = controller.Obter(id);
            if (r == null) return;
            tb_id.Text = id.ToString();
            tb_nome.Text = Banco.LerTexto(r["nome"]);
            tb_documento.Text = Banco.LerTexto(r["documento"]);
            tb_email.Text = Banco.LerTexto(r["email"]);
            tb_telefone.Text = Banco.LerTexto(r["telefone"]);
            tb_contato.Text = Banco.LerTexto(r["contato"]);
            tb_cidade.Text = Banco.LerTexto(r["cidade"]);
            tb_observacao.Text = Banco.LerTexto(r["observacao"]);
            cb_status.SelectedValue = Banco.LerTexto(r["status"]);
        }

        protected override void LimparCampos()
        {
            foreach (var tb in new[] { tb_id, tb_nome, tb_documento, tb_email, tb_telefone, tb_contato, tb_cidade, tb_observacao }) tb.Clear();
            if (cb_status.Items.Count > 0) cb_status.SelectedIndex = 0;
        }

        protected override void HabilitarCampos(bool h)
        {
            foreach (Control c in new Control[] { tb_nome, tb_documento, tb_email, tb_telefone, tb_contato, tb_cidade, tb_observacao, cb_status }) c.Enabled = h;
        }

        protected override int Gravar(bool inclusao)
        {
            try
            {
                int id = inclusao ? 0 : int.Parse(tb_id.Text);
                return controller.Gravar(id, tb_nome.Text, tb_documento.Text, tb_email.Text, tb_telefone.Text, tb_contato.Text,
                    tb_cidade.Text, tb_observacao.Text, Ui.ValorTexto(cb_status));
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

        protected override string DescricaoRegistro(int id) => tb_nome.Text;
    }
}
