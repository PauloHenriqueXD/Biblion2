using Biblion.Entities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Biblion.Apresentacao
{
    /// <summary>
    /// Tela base dos cadastros novos. Monta, por código, o mesmo layout das telas existentes
    /// (filtros, barra Primeiro/Anterior/Próximo/Último/Incluir/Alterar/Excluir/Sair, abas Lista e Dados,
    /// botões Gravar/Cancelar e contador de registros) e controla o fluxo de inclusão/alteração.
    /// Cada tela filha só precisa dizer como listar, carregar, limpar, habilitar e gravar seus dados.
    /// </summary>
    public class F_CadastroBase : Form
    {
        protected GroupBox gb_filtros;
        protected TextBox tb_filtro;
        protected Label lb_filtro;
        protected ComboBox cb_filtroStatus;
        protected Label lb_filtroStatus;
        protected ToolStrip toolStrip1;
        protected ToolStripButton tsb_primeiro, tsb_anterior, tsb_proximo, tsb_ultimo, tsb_incluir, tsb_alterar, tsb_excluir, tsb_sair;
        protected TabControl tbc_control;
        protected TabPage tbp_lista, tbp_dados;
        protected DataGridView dgv_lista;
        protected Panel pnl_campos;      // área onde a tela filha coloca seus campos
        protected Panel pnl_botoes;
        protected Button btn_gravar, btn_cancelar;
        protected Label lb_registros;

        protected string tipoAcao = null;   // null = navegando | "inclusao" | "alteracao"
        private readonly List<ToolStripItem> botoesExtras = new List<ToolStripItem>();
        private bool carregando = true;

        /// <summary>Id do registro selecionado na grid (0 se nenhum).</summary>
        protected int IdSelecionado =>
            dgv_lista.CurrentRow != null && int.TryParse(dgv_lista.CurrentRow.Cells[0].Value?.ToString(), out int id) ? id : 0;

        public F_CadastroBase()
        {
            MontarLayout();
            Load += (s, e) => AoCarregar();
            Shown += (s, e) => dgv_lista.Focus();
        }

        // ================== Pontos de extensão para as telas filhas ==================

        /// <summary>Opções do filtro de status (a 1ª é o padrão). Retorne null para esconder o filtro.</summary>
        protected virtual Dictionary<string, string> OpcoesFiltroStatus() => null;
        protected virtual string RotuloFiltro => "Buscar:";
        protected virtual DataTable Listar(string termo, string status) => new DataTable();
        protected virtual void CarregarRegistro(int id) { }
        protected virtual void LimparCampos() { }
        protected virtual void HabilitarCampos(bool habilitar) { }
        /// <summary>Grava a inclusão/alteração. Retorne o id gravado, ou 0 se não gravou.</summary>
        protected virtual int Gravar(bool inclusao) => 0;
        protected virtual bool Excluir(int id) => false;
        protected virtual string DescricaoRegistro(int id) => "nº " + id;
        /// <summary>Chamado ao abrir a tela, antes de carregar a grid (ex.: preencher combos).</summary>
        protected virtual void PrepararTela() { }
        /// <summary>Pode impedir a alteração de um registro (ex.: venda cancelada). Retorne a mensagem, ou null.</summary>
        protected virtual string BloqueioAlteracao(int id) => null;
        protected virtual Control PrimeiroCampo => null;

        protected bool PermiteIncluir { get => tsb_incluir.Visible; set => tsb_incluir.Visible = value; }
        protected bool PermiteAlterar { get => tsb_alterar.Visible; set => tsb_alterar.Visible = value; }
        protected bool PermiteExcluir { get => tsb_excluir.Visible; set => tsb_excluir.Visible = value; }

        /// <summary>Adiciona um botão de ação na barra (antes do Sair).</summary>
        protected ToolStripButton AdicionarBotao(string texto, Image imagem, Action acao)
        {
            var b = NovoBotao(texto, imagem);
            b.Click += (s, e) => acao();
            int pos = toolStrip1.Items.IndexOf(tsb_sair) - 1; // antes do separador do Sair
            toolStrip1.Items.Insert(pos, b);
            botoesExtras.Add(b);
            return b;
        }

        /// <summary>Adiciona rótulo + controle na área de campos, na posição (x, y).</summary>
        protected T Campo<T>(string rotulo, T controle, int x, int y, int largura) where T : Control
        {
            pnl_campos.Controls.Add(new Label { Text = rotulo, AutoSize = true, Location = new Point(x - 3, y) });
            controle.Location = new Point(x, y + 16);
            controle.Width = largura;
            controle.Enabled = false;
            pnl_campos.Controls.Add(controle);
            return controle;
        }

        protected TextBox CampoId(int x = 14, int y = 8)
        {
            var tb = Campo("ID", new TextBox { ReadOnly = true, TabStop = false }, x, y, 70);
            tb.Enabled = true;
            return tb;
        }

        protected static ComboBox NovoCombo() => new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };

        /// <summary>Recarrega a grid mantendo o filtro atual e tenta selecionar o id informado.</summary>
        protected void AtualizarLista(int selecionarId = 0)
        {
            if (carregando) return;
            try
            {
                string status = cb_filtroStatus.Visible ? Ui.ValorTexto(cb_filtroStatus) : "";
                dgv_lista.DataSource = Listar(tb_filtro.Text.Trim(), status);
                Ui.FormatarGrid(dgv_lista);
                AjustarGrid(dgv_lista);
                lb_registros.Text = dgv_lista.Rows.Count + " Regs";

                if (selecionarId > 0) Selecionar(selecionarId);
                if (dgv_lista.Rows.Count == 0 && string.IsNullOrEmpty(tipoAcao)) LimparCampos();
            }
            catch (Exception ex)
            {
                Ui.Erro("Erro ao carregar a lista: " + ex.Message);
            }
        }

        /// <summary>Permite à tela filha ajustar colunas da grid depois de carregada.</summary>
        protected virtual void AjustarGrid(DataGridView dgv) { }

        protected void Selecionar(int id)
        {
            foreach (DataGridViewRow row in dgv_lista.Rows)
            {
                if (row.Cells[0].Value?.ToString() == id.ToString())
                {
                    dgv_lista.CurrentCell = row.Cells[0];
                    row.Selected = true;
                    return;
                }
            }
        }

        /// <summary>Recarrega o registro selecionado nos campos (quando não está editando).</summary>
        protected void RecarregarSelecionado()
        {
            if (!string.IsNullOrEmpty(tipoAcao)) return;
            int id = IdSelecionado;
            if (id > 0) CarregarRegistro(id); else LimparCampos();
        }

        // ================== Fluxo padrão ==================

        private void AoCarregar()
        {
            // Só agora a área de campos entra na aba: as telas filhas já posicionaram os campos no tamanho de
            // projeto (957x405) e o Dock = Fill redimensiona tudo respeitando as âncoras.
            tbp_dados.Controls.Add(pnl_campos);
            pnl_campos.BringToFront();

            Icon = Ui.IconeSistema();
            try
            {
                PrepararTela();
            }
            catch (Exception ex)
            {
                Ui.Erro("Erro ao preparar a tela: " + ex.Message);
            }

            var opcoes = OpcoesFiltroStatus();
            if (opcoes != null)
            {
                Ui.PreencherCombo(cb_filtroStatus, opcoes);
            }
            else
            {
                cb_filtroStatus.Visible = false;
                lb_filtroStatus.Visible = false;
            }
            lb_filtro.Text = RotuloFiltro;
            tb_filtro.Left = lb_filtro.Right + 4;
            lb_filtroStatus.Left = Math.Max(lb_filtroStatus.Left, tb_filtro.Right + 12);
            cb_filtroStatus.Left = lb_filtroStatus.Right + 4;

            HabilitarCampos(false);
            carregando = false;
            AtualizarLista();
            if (dgv_lista.Rows.Count > 0) Globais.primeiro(dgv_lista);
            RecarregarSelecionado();
        }

        private void Incluir()
        {
            tipoAcao = "inclusao";
            LimparCampos();
            EntrarEdicao();
        }

        private void Alterar()
        {
            int id = IdSelecionado;
            if (id == 0) { Ui.Aviso("Selecione um registro para alterar."); return; }

            string bloqueio = BloqueioAlteracao(id);
            if (bloqueio != null) { Ui.Aviso(bloqueio); return; }

            tipoAcao = "alteracao";
            CarregarRegistro(id);
            EntrarEdicao();
        }

        private void ExcluirSelecionado()
        {
            int id = IdSelecionado;
            if (id == 0) { Ui.Aviso("Selecione um registro para excluir."); return; }

            if (!Ui.Confirmar($"Tem certeza de que deseja excluir o registro {DescricaoRegistro(id)}?")) return;

            try
            {
                if (Excluir(id))
                {
                    AtualizarLista();
                    RecarregarSelecionado();
                    Ui.Info("Registro excluído com sucesso!");
                }
            }
            catch (Exception ex)
            {
                Ui.Erro("Erro ao excluir: " + ex.Message);
            }
        }

        private void EntrarEdicao()
        {
            tbc_control.SelectedTab = tbp_dados;
            HabilitarCampos(true);
            ConfigurarBotoes();
            PrimeiroCampo?.Focus();
        }

        private void SairEdicao()
        {
            tipoAcao = null;
            HabilitarCampos(false);
            ConfigurarBotoes();
            tbc_control.SelectedTab = tbp_lista;
        }

        private void ConfigurarBotoes()
        {
            bool editando = !string.IsNullOrEmpty(tipoAcao);
            btn_gravar.Enabled = editando;
            btn_cancelar.Enabled = editando;
            foreach (ToolStripItem item in toolStrip1.Items)
            {
                if (item is ToolStripButton) item.Enabled = !editando;
            }
            tb_filtro.Enabled = !editando;
            cb_filtroStatus.Enabled = !editando;
        }

        private void GravarClick()
        {
            bool inclusao = tipoAcao == "inclusao";
            int id;
            try
            {
                id = Gravar(inclusao);
            }
            catch (Exception ex)
            {
                Ui.Erro("Erro ao gravar: " + ex.Message);
                return;
            }
            if (id <= 0) return; // a tela filha já avisou o motivo; mantém os dados para correção

            if (inclusao && Ui.Confirmar("Registro gravado com sucesso!\n\nDeseja cadastrar mais um registro?"))
            {
                AtualizarLista(id);
                tipoAcao = "inclusao";
                LimparCampos();
                PrimeiroCampo?.Focus();
                return;
            }

            if (!inclusao) Ui.Info("Registro gravado com sucesso!");
            SairEdicao();
            AtualizarLista(id);
            RecarregarSelecionado();
        }

        private void CancelarClick()
        {
            SairEdicao();
            RecarregarSelecionado();
        }

        // ================== Montagem do layout (equivale ao Designer das outras telas) ==================

        private ToolStripButton NovoBotao(string texto, Image imagem)
        {
            return new ToolStripButton
            {
                AutoSize = false,
                Size = new Size(texto.Length > 9 ? 80 : 60, 51),
                Image = imagem,
                ImageScaling = ToolStripItemImageScaling.None,
                ImageTransparentColor = Color.Magenta,
                Text = texto,
                TextImageRelation = TextImageRelation.ImageAboveText
            };
        }

        private void MontarLayout()
        {
            SuspendLayout();
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(971, 600);
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;

            // Filtros
            gb_filtros = new GroupBox { Dock = DockStyle.Top, Height = 44 };
            lb_filtro = new Label { Text = "Buscar:", AutoSize = true, Location = new Point(6, 17) };
            tb_filtro = new TextBox { Location = new Point(60, 14), Width = 271 };
            lb_filtroStatus = new Label { Text = "Status:", AutoSize = true, Location = new Point(347, 17) };
            cb_filtroStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(393, 14), Width = 153 };
            gb_filtros.Controls.AddRange(new Control[] { lb_filtro, tb_filtro, lb_filtroStatus, cb_filtroStatus });
            tb_filtro.TextChanged += (s, e) => AtualizarLista();
            cb_filtroStatus.SelectedValueChanged += (s, e) => AtualizarLista();

            // Barra de botões
            var pnl_barra = new Panel { Dock = DockStyle.Top, Height = 57, BorderStyle = BorderStyle.Fixed3D };
            toolStrip1 = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, ImageScalingSize = new Size(32, 32), Padding = new Padding(0), Stretch = true };
            tsb_primeiro = NovoBotao("Primeiro", Properties.Resources.arrow_top_15603);
            tsb_anterior = NovoBotao("Anterior", Properties.Resources.arrow_left_15601);
            tsb_proximo = NovoBotao("Próximo", Properties.Resources.arrow_right_15600);
            tsb_ultimo = NovoBotao("Último", Properties.Resources.arrow_bottom_15602);
            tsb_incluir = NovoBotao("Incluir", Properties.Resources.new_page_document_16676);
            tsb_alterar = NovoBotao("Alterar", Properties.Resources.business_ordering_pencil_table_2333);
            tsb_excluir = NovoBotao("Excluir", Properties.Resources.delete_remove_page_document_16678);
            tsb_sair = NovoBotao("Sair", Properties.Resources.Logout_37127);
            tsb_sair.ImageScaling = ToolStripItemImageScaling.SizeToFit;
            toolStrip1.Items.AddRange(new ToolStripItem[] {
                new ToolStripSeparator(), tsb_primeiro, tsb_anterior, tsb_proximo, tsb_ultimo,
                new ToolStripSeparator(), tsb_incluir, tsb_alterar, tsb_excluir,
                new ToolStripSeparator(), tsb_sair, new ToolStripSeparator() });
            pnl_barra.Controls.Add(toolStrip1);

            tsb_primeiro.Click += (s, e) => Globais.primeiro(dgv_lista);
            tsb_anterior.Click += (s, e) => Globais.anterior(dgv_lista);
            tsb_proximo.Click += (s, e) => Globais.proximo(dgv_lista);
            tsb_ultimo.Click += (s, e) => Globais.ultimo(dgv_lista);
            tsb_incluir.Click += (s, e) => Incluir();
            tsb_alterar.Click += (s, e) => Alterar();
            tsb_excluir.Click += (s, e) => ExcluirSelecionado();
            tsb_sair.Click += (s, e) => Close();

            // Abas
            tbc_control = new TabControl { Dock = DockStyle.Fill };
            tbp_lista = new TabPage("Lista") { Padding = new Padding(3), UseVisualStyleBackColor = true };
            tbp_dados = new TabPage("Dados") { Padding = new Padding(3), UseVisualStyleBackColor = true };
            tbc_control.TabPages.Add(tbp_lista);
            tbc_control.TabPages.Add(tbp_dados);
            tbc_control.KeyDown += (s, e) => Globais.ControleDeKeys(dgv_lista, tbc_control, e, tipoAcao);

            dgv_lista = Ui.NovaGrid();
            dgv_lista.SelectionChanged += (s, e) => RecarregarSelecionado();
            dgv_lista.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0 && PermiteAlterar) Alterar(); };
            tbp_lista.Controls.Add(dgv_lista);

            // O tamanho inicial precisa ser o tamanho real da área (e não o padrão 200x100), porque os controles
            // ancorados embaixo/à direita guardam a distância até a borda no momento em que são adicionados.
            pnl_campos = new Panel { Dock = DockStyle.Fill, BorderStyle = BorderStyle.Fixed3D, AutoScroll = true, Size = new Size(957, 405) };
            pnl_botoes = new Panel { Dock = DockStyle.Bottom, Height = 40, BorderStyle = BorderStyle.FixedSingle };
            btn_gravar = new Button { Text = "Gravar", Location = new Point(273, 3), Size = new Size(128, 34), Enabled = false };
            btn_cancelar = new Button { Text = "Cancelar", Location = new Point(488, 3), Size = new Size(126, 34), Enabled = false };
            btn_gravar.Click += (s, e) => GravarClick();
            btn_cancelar.Click += (s, e) => CancelarClick();
            pnl_botoes.Controls.Add(btn_gravar);
            pnl_botoes.Controls.Add(btn_cancelar);
            tbp_dados.Controls.Add(pnl_botoes); // pnl_campos entra no Load (ver AoCarregar)

            // Rodapé
            var pnl_rodape = new Panel { Dock = DockStyle.Bottom, Height = 20, BorderStyle = BorderStyle.Fixed3D };
            lb_registros = new Label { AutoSize = true, Location = new Point(3, 0) };
            pnl_rodape.Controls.Add(lb_registros);

            // Ordem de docking: o último adicionado é posicionado primeiro
            Controls.Add(tbc_control);
            Controls.Add(pnl_barra);
            Controls.Add(gb_filtros);
            Controls.Add(pnl_rodape);
            ResumeLayout(false);
        }
    }
}
