using Biblion.DAL;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Biblion.Apresentacao
{
    /// <summary>
    /// Controle de estoque: saldo de cada livro, preço de venda, estoque mínimo e histórico de movimentos.
    /// Entradas (compras), saídas avulsas e ajustes de inventário são lançados pelos botões da barra.
    /// </summary>
    public class F_Estoque : F_CadastroBase
    {
        private readonly EstoqueController controller = new EstoqueController();
        private readonly TextBox tb_id, tb_titulo, tb_saldo;
        private readonly NumericUpDown nud_preco, nud_minimo;
        private readonly DataGridView dgv_movimentos;

        public F_Estoque()
        {
            Text = "Controle de Estoque";
            PermiteIncluir = false;
            PermiteExcluir = false;

            tb_id = CampoId();
            tb_titulo = Campo("Livro", new TextBox { ReadOnly = true }, 90, 8, 500);
            tb_saldo = Campo("Saldo atual", new TextBox { ReadOnly = true, TextAlign = HorizontalAlignment.Right }, 596, 8, 100);
            nud_preco = Campo("Preço de venda (R$)", new NumericUpDown { Maximum = 100000, DecimalPlaces = 2, ThousandsSeparator = true }, 702, 8, 120);
            nud_minimo = Campo("Estoque mínimo", new NumericUpDown { Maximum = 100000 }, 828, 8, 108);
            tb_titulo.Enabled = tb_saldo.Enabled = true;

            pnl_campos.Controls.Add(new Label { Text = "Movimentações do livro", AutoSize = true, Location = new Point(11, 56), Font = new Font(Font, FontStyle.Bold) });
            dgv_movimentos = Ui.NovaGrid();
            dgv_movimentos.Dock = DockStyle.None;
            dgv_movimentos.Location = new Point(14, 74);
            dgv_movimentos.Size = new Size(922, 300);
            dgv_movimentos.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            pnl_campos.Controls.Add(dgv_movimentos);

            AdicionarBotao("Entrada", Properties.Resources.new_page_document_16676, Entrada);
            AdicionarBotao("Saída", Properties.Resources.delete_remove_page_document_16678, Saida);
            AdicionarBotao("Inventário", Properties.Resources.funcoes, Ajuste);
            AdicionarBotao("Excluir mov.", Properties.Resources.funcoes2, ExcluirMovimento);
        }

        protected override string RotuloFiltro => "Título/ISBN:";
        protected override Control PrimeiroCampo => nud_preco;
        protected override Dictionary<string, string> OpcoesFiltroStatus() =>
            Ui.Opcoes("T", "Todos", "B", "Abaixo do mínimo", "Z", "Sem estoque", "P", "Com estoque");

        protected override DataTable Listar(string termo, string status) => controller.ListarLivros(termo, status);

        protected override void AjustarGrid(DataGridView dgv)
        {
            foreach (DataGridViewRow row in dgv.Rows)
            {
                int saldo = Convert.ToInt32(row.Cells["Saldo"].Value ?? 0);
                int minimo = Convert.ToInt32(row.Cells["Mínimo"].Value ?? 0);
                if (saldo <= 0) row.DefaultCellStyle.ForeColor = Color.Firebrick;
                else if (saldo < minimo) row.DefaultCellStyle.ForeColor = Color.DarkOrange;
            }
        }

        protected override void CarregarRegistro(int id)
        {
            DataTable t = Banco.Consultar("SELECT titulo, preco, estoque_minimo FROM tblivros WHERE id = @id", "@id", id);
            if (t.Rows.Count == 0) return;
            tb_id.Text = id.ToString();
            tb_titulo.Text = Banco.LerTexto(t.Rows[0]["titulo"]);
            tb_saldo.Text = EstoqueController.Saldo(id).ToString();
            nud_preco.Value = Math.Min(nud_preco.Maximum, Banco.LerDecimal(t.Rows[0]["preco"]));
            nud_minimo.Value = Math.Min(nud_minimo.Maximum, Banco.LerInt(t.Rows[0]["estoque_minimo"]));
            dgv_movimentos.DataSource = controller.ListarMovimentos(id);
            Ui.FormatarGrid(dgv_movimentos);
        }

        protected override void LimparCampos()
        {
            tb_id.Clear();
            tb_titulo.Clear();
            tb_saldo.Clear();
            nud_preco.Value = 0;
            nud_minimo.Value = 0;
            dgv_movimentos.DataSource = null;
        }

        protected override void HabilitarCampos(bool h)
        {
            nud_preco.Enabled = h;
            nud_minimo.Enabled = h;
        }

        protected override int Gravar(bool inclusao)
        {
            int id = int.Parse(tb_id.Text);
            controller.DefinirPrecoEMinimo(id, nud_preco.Value, (int)nud_minimo.Value);
            return id;
        }

        private int LivroSelecionado()
        {
            int id = IdSelecionado;
            if (id == 0) Ui.Aviso("Selecione um livro na lista.");
            return id;
        }

        private void Concluir(int livroId)
        {
            AtualizarLista(livroId);
            RecarregarSelecionado();
        }

        private void Entrada()
        {
            int livro = LivroSelecionado();
            if (livro == 0) return;

            var fornecedores = new FornecedorController().ListarAtivos();
            var d = new F_Dialogo("Entrada no estoque (compra)");
            d.Texto(tb_titulo.Text);
            var qtd = d.Numero("Quantidade", 1, 1, 100000);
            var cbForn = d.Combo("Fornecedor", fornecedores.AsEnumerable().Select(r => new KeyValuePair<int, string>(Convert.ToInt32(r["id"]), r["nome"].ToString())), "(nenhum)");
            var valor = d.Numero("Custo unitário (R$)", 0, 0, 100000, 2);
            var obs = d.CampoTexto("Observação (nota fiscal, etc.)");
            var gerar = d.Opcao("Lançar conta a pagar para o fornecedor", false);
            var venc = d.Data("Vencimento da conta", DateTime.Today.AddDays(30));
            d.Validar(() => gerar.Checked && valor.Value <= 0 ? "Informe o custo unitário para gerar a conta a pagar." : null);

            if (d.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                int forn = Ui.ValorInt(cbForn);
                controller.Entrada(livro, (int)qtd.Value, forn > 0 ? forn : (int?)null, valor.Value, obs.Text, gerar.Checked, venc.Value);
                Concluir(livro);
                Ui.Info("Entrada registrada!" + (gerar.Checked ? "\nConta a pagar lançada no Financeiro." : ""));
            }
            catch (ApplicationException ex) { Ui.Aviso(ex.Message); }
            catch (Exception ex) { Ui.Erro("Erro na entrada: " + ex.Message); }
        }

        private void Saida()
        {
            int livro = LivroSelecionado();
            if (livro == 0) return;

            var d = new F_Dialogo("Saída avulsa do estoque");
            d.Texto(tb_titulo.Text + "  (saldo: " + tb_saldo.Text + ")");
            var qtd = d.Numero("Quantidade", 1, 1, 100000);
            var motivo = d.Combo("Motivo", Ui.Opcoes("PERDA", "Perda / avaria", "DOACAO", "Doação", "USO_INTERNO", "Uso interno (vira exemplar)", "SAIDA", "Outros"));
            var obs = d.CampoTexto("Observação");
            if (d.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                controller.Saida(livro, (int)qtd.Value, Ui.ValorTexto(motivo), obs.Text);
                Concluir(livro);
            }
            catch (ApplicationException ex) { Ui.Aviso(ex.Message); }
            catch (Exception ex) { Ui.Erro("Erro na saída: " + ex.Message); }
        }

        private void Ajuste()
        {
            int livro = LivroSelecionado();
            if (livro == 0) return;

            var d = new F_Dialogo("Inventário / ajuste de saldo");
            d.Texto(tb_titulo.Text + "\nSaldo no sistema: " + tb_saldo.Text);
            var contado = d.Numero("Quantidade contada na prateleira", Math.Max(0, EstoqueController.Saldo(livro)), 0, 100000);
            var obs = d.CampoTexto("Observação", "Ajuste de inventário");
            if (d.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                int dif = controller.Ajustar(livro, (int)contado.Value, obs.Text);
                Concluir(livro);
                Ui.Info(dif == 0 ? "O saldo já estava correto." : $"Saldo ajustado ({(dif > 0 ? "+" : "")}{dif}).");
            }
            catch (Exception ex) { Ui.Erro("Erro no ajuste: " + ex.Message); }
        }

        private void ExcluirMovimento()
        {
            int livro = IdSelecionado;
            if (dgv_movimentos.CurrentRow == null || livro == 0)
            {
                Ui.Aviso("Abra a aba Dados e selecione o movimento que deseja excluir.");
                tbc_control.SelectedTab = tbp_dados;
                return;
            }
            int mov = Convert.ToInt32(dgv_movimentos.CurrentRow.Cells["Id"].Value);
            if (!Ui.Confirmar($"Excluir o movimento nº {mov}? O saldo será recalculado.")) return;
            try
            {
                controller.ExcluirMovimento(mov);
                Concluir(livro);
            }
            catch (ApplicationException ex) { Ui.Aviso(ex.Message); }
            catch (Exception ex) { Ui.Erro("Erro ao excluir: " + ex.Message); }
        }
    }
}
