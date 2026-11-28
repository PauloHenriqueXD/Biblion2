using Biblion.DAL;
using Biblion.Entities;
using Biblion.Services;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Biblion.Apresentacao
{
    public partial class Principal : Form
    {
        // Níveis de acesso: 0 = Básico | 1 = Gerente | 2 = Master
        private const int Basico = 0, Gerente = 1, Master = 2;

        private FlowLayoutPanel pnl_painel;
        private Label lb_usuario, lb_tituloPainel;

        public Principal()
        {
            InitializeComponent();
            if (Globais.logado != true)
            {
                Application.Exit();
            }
            MontarMenus();
            MontarPainel();
            lbversao.Text = "Versão: " + Globais.versao;
            Activated += (s, e) => AtualizarPainel();
        }

        private void AbreForm(int nivel, Form f)
        {
            if (Globais.logado)
            {
                if (Globais.nivel >= nivel)
                {
                    f.ShowDialog();
                    lbversao.Text = "Versão: " + Globais.versao;
                    AtualizarPainel();
                }
                else
                {
                    MessageBox.Show("Nível de Acesso Não Permitido!");
                }
            }
            else
            {
                MessageBox.Show("Necessário Estar Logado");
            }
        }

        private bool TemAcesso(int nivel)
        {
            if (Globais.logado && Globais.nivel >= nivel) return true;
            MessageBox.Show("Nível de Acesso Não Permitido!");
            return false;
        }

        // ================== Menus (os novos módulos são adicionados por código) ==================

        private static ToolStripMenuItem Item(string texto, EventHandler clique, Keys atalho = Keys.None)
        {
            var item = new ToolStripMenuItem(texto, null, clique);
            if (atalho != Keys.None) item.ShortcutKeys = atalho;
            return item;
        }

        private void MontarMenus()
        {
            gerenciamentoToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[]
            {
                new ToolStripSeparator(),
                Item("Exemplares", (s, e) => AbreForm(Basico, new F_Exemplares())),
                Item("Fornecedores / Editoras", (s, e) => AbreForm(Basico, new F_Fornecedores())),
            });

            movimentacoesToolStripMenuItem.DropDownItems.Insert(0, Item("Empréstimos e Devoluções", (s, e) => AbreForm(Basico, new F_Emprestimos()), Keys.F2));
            movimentacoesToolStripMenuItem.DropDownItems.Insert(1, Item("Reservas", (s, e) => AbreForm(Basico, new F_Reservas()), Keys.F3));
            movimentacoesToolStripMenuItem.DropDownItems.Insert(2, new ToolStripSeparator());
            movimentacoesToolStripMenuItem.DropDownItems.Insert(3, Item("Vendas (PDV)", (s, e) => AbreForm(Basico, new F_Vendas()), Keys.F4));
            movimentacoesToolStripMenuItem.DropDownItems.Insert(4, Item("Estoque", (s, e) => AbreForm(Basico, new F_Estoque()), Keys.F5));
            movimentacoesToolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());
            movimentacoesToolStripMenuItem.DropDownItems.Add(Item("Financeiro (contas a pagar / receber)", (s, e) => AbreForm(Gerente, new F_Financeiro()), Keys.F6));

            relatóriosToolStripMenuItem.Click += (s, e) => AbreForm(Gerente, new F_Relatorios());

            utilitáriosToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[]
            {
                Item("Configurações do sistema", (s, e) => { if (TemAcesso(Master)) { F_Configuracoes.Abrir(this); AtualizarPainel(); } }),
                new ToolStripSeparator(),
                Item("Fazer backup agora", (s, e) => FazerBackup()),
                Item("Restaurar backup...", (s, e) => RestaurarBackup()),
                Item("Abrir pasta de backups", (s, e) => { if (TemAcesso(Master)) Process.Start("explorer.exe", BackupService.PastaBackup); }),
                new ToolStripSeparator(),
                Item("Atualizar painel", (s, e) => AtualizarPainel(), Keys.F12),
            });

            ajudaToolStripMenuItem.DropDownItems.Add(Item("Sobre o Biblion", (s, e) => Sobre()));
        }

        // ================== Painel inicial (dashboard) ==================

        private void MontarPainel()
        {
            var fundo = Color.FromArgb(244, 246, 248);
            var area = new Panel { Dock = DockStyle.Fill, BackColor = fundo };
            lb_tituloPainel = new Label
            {
                Dock = DockStyle.Top,
                Height = 48,
                Padding = new Padding(22, 14, 0, 0),
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                BackColor = fundo
            };
            pnl_painel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(16, 4, 16, 16), BackColor = fundo };
            area.Controls.Add(pnl_painel);
            area.Controls.Add(lb_tituloPainel);
            Controls.Add(area);
            area.BringToFront(); // fica entre o menu e o rodapé

            lb_usuario = new Label { AutoSize = true, Location = new Point(10, 22) };
            panel1.Controls.Add(lb_usuario);
        }

        private class Card
        {
            public string Titulo, Valor, Detalhe;
            public Color Cor;
            public Action Abrir;
        }

        private static int Inteiro(string sql, params object[] p) => Convert.ToInt32(Banco.Escalar(sql, p));
        private static decimal Valor(string sql, params object[] p) => Banco.LerDecimal(Banco.Escalar(sql, p));

        private List<Card> CalcularCards()
        {
            DateTime hoje = DateTime.Today;
            DateTime inicioMes = new DateTime(hoje.Year, hoje.Month, 1);
            Color azul = Color.FromArgb(37, 99, 235), verde = Color.FromArgb(22, 128, 61), vermelho = Color.FromArgb(185, 28, 28),
                  laranja = Color.FromArgb(194, 106, 0), cinza = Color.FromArgb(71, 85, 105);

            int atrasados = Inteiro("SELECT COUNT(*) FROM tbemprestimos WHERE status = 'A' AND data_prevista < @h", "@h", hoje);
            int vencemHoje = Inteiro("SELECT COUNT(*) FROM tbemprestimos WHERE status = 'A' AND data_prevista = @h", "@h", hoje);
            int abertos = Inteiro("SELECT COUNT(*) FROM tbemprestimos WHERE status = 'A'");
            int reservasDisp = Inteiro("SELECT COUNT(*) FROM tbreservas WHERE status = 'D'");
            int reservasAguard = Inteiro("SELECT COUNT(*) FROM tbreservas WHERE status = 'A'");
            int vendasHoje = Inteiro("SELECT COUNT(*) FROM tbvendas WHERE status = 'F' AND data >= @h", "@h", hoje);
            decimal totalHoje = Valor("SELECT COALESCE(SUM(total), 0) FROM tbvendas WHERE status = 'F' AND data >= @h", "@h", hoje);
            decimal totalMes = Valor("SELECT COALESCE(SUM(total), 0) FROM tbvendas WHERE status = 'F' AND data >= @m", "@m", inicioMes);
            decimal receber = Valor("SELECT COALESCE(SUM(valor), 0) FROM tbfinanceiro WHERE status = 'A' AND tipo = 'R'");
            decimal receberVencido = Valor("SELECT COALESCE(SUM(valor), 0) FROM tbfinanceiro WHERE status = 'A' AND tipo = 'R' AND vencimento < @h", "@h", hoje);
            decimal pagar7 = Valor("SELECT COALESCE(SUM(valor), 0) FROM tbfinanceiro WHERE status = 'A' AND tipo = 'P' AND vencimento <= @d", "@d", hoje.AddDays(7));
            int estoqueBaixo = Inteiro($"SELECT COUNT(*) FROM tblivros l WHERE l.status = 'A' AND l.estoque_minimo > 0 AND {EstoqueController.SqlSaldo} < l.estoque_minimo");
            int consigVencidas = Inteiro("SELECT COUNT(*) FROM tbconsignacoes WHERE status = 'A' AND data_prevista_acerto < @h", "@h", hoje);
            int livros = Inteiro("SELECT COUNT(*) FROM tblivros WHERE status = 'A'");
            int exemplares = Inteiro("SELECT COUNT(*) FROM tbexemplares WHERE situacao <> 'B'");
            int disponiveis = Inteiro("SELECT COUNT(*) FROM tbexemplares WHERE situacao = 'D'");
            int clientes = Inteiro("SELECT COUNT(*) FROM tbcliente WHERE status = 'A'");

            return new List<Card>
            {
                new Card { Titulo = "Empréstimos em atraso", Valor = atrasados.ToString(), Detalhe = $"{abertos} em aberto · {vencemHoje} vencem hoje",
                           Cor = atrasados > 0 ? vermelho : verde, Abrir = () => AbreForm(Basico, new F_Emprestimos()) },
                new Card { Titulo = "Reservas p/ retirada", Valor = reservasDisp.ToString(), Detalhe = $"{reservasAguard} aguardando na fila",
                           Cor = reservasDisp > 0 ? laranja : cinza, Abrir = () => AbreForm(Basico, new F_Reservas()) },
                new Card { Titulo = "Vendas hoje", Valor = Ui.Moeda(totalHoje), Detalhe = $"{vendasHoje} venda(s) · mês: {Ui.Moeda(totalMes)}",
                           Cor = verde, Abrir = () => AbreForm(Basico, new F_Vendas()) },
                new Card { Titulo = "A receber em aberto", Valor = Ui.Moeda(receber), Detalhe = $"vencido: {Ui.Moeda(receberVencido)}",
                           Cor = receberVencido > 0 ? vermelho : azul, Abrir = () => AbreForm(Gerente, new F_Financeiro()) },
                new Card { Titulo = "A pagar (próx. 7 dias)", Valor = Ui.Moeda(pagar7), Detalhe = "inclui contas vencidas",
                           Cor = pagar7 > 0 ? laranja : cinza, Abrir = () => AbreForm(Gerente, new F_Financeiro()) },
                new Card { Titulo = "Estoque abaixo do mínimo", Valor = estoqueBaixo.ToString(), Detalhe = "livros para repor",
                           Cor = estoqueBaixo > 0 ? laranja : verde, Abrir = () => AbreForm(Basico, new F_Estoque()) },
                new Card { Titulo = "Consignações vencidas", Valor = consigVencidas.ToString(), Detalhe = "acerto previsto já passou",
                           Cor = consigVencidas > 0 ? vermelho : verde, Abrir = () => AbreForm(Basico, new F_Consignacoes()) },
                new Card { Titulo = "Acervo", Valor = livros.ToString(), Detalhe = $"títulos · {exemplares} exemplares ({disponiveis} disponíveis)",
                           Cor = azul, Abrir = () => AbreForm(Basico, new F_Livros()) },
                new Card { Titulo = "Clientes ativos", Valor = clientes.ToString(), Detalhe = "cadastrados",
                           Cor = cinza, Abrir = () => AbreForm(Basico, new F_Clientes()) },
            };
        }

        private void AtualizarPainel()
        {
            if (pnl_painel == null) return;
            lb_usuario.Text = $"Usuário: {Globais.usuarioNome} ({Globais.usuarioLogin}) · Nível: {(Globais.nivel >= Master ? "Master" : Globais.nivel == Gerente ? "Gerente" : "Básico")}";

            List<Card> cards;
            try { cards = CalcularCards(); }
            catch (Exception ex)
            {
                pnl_painel.Controls.Clear();
                pnl_painel.Controls.Add(new Label { Text = "Não foi possível carregar o painel: " + ex.Message, AutoSize = true });
                return;
            }

            lb_tituloPainel.Text = $"Painel · {DateTime.Now:dddd, dd 'de' MMMM 'de' yyyy}  ·  clique em um quadro para abrir";
            pnl_painel.SuspendLayout();
            pnl_painel.Controls.Clear();
            foreach (var c in cards) pnl_painel.Controls.Add(CriarCard(c));
            pnl_painel.ResumeLayout();
        }

        private Control CriarCard(Card c)
        {
            var p = new Panel { Size = new Size(250, 112), Margin = new Padding(6), BackColor = Color.White, Cursor = Cursors.Hand };
            var faixa = new Panel { Dock = DockStyle.Left, Width = 6, BackColor = c.Cor };
            var lbTitulo = new Label { Text = c.Titulo, Location = new Point(16, 10), AutoSize = true, Font = new Font("Segoe UI", 9.5f), ForeColor = Color.FromArgb(71, 85, 105) };
            var lbValor = new Label { Text = c.Valor, Location = new Point(14, 32), AutoSize = true, Font = new Font("Segoe UI", 20f, FontStyle.Bold), ForeColor = c.Cor };
            var lbDetalhe = new Label { Text = c.Detalhe, Location = new Point(16, 82), Size = new Size(228, 26), Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(100, 116, 139) };
            p.Controls.AddRange(new Control[] { lbTitulo, lbValor, lbDetalhe, faixa });
            p.Paint += (s, e) => ControlPaint.DrawBorder(e.Graphics, p.ClientRectangle, Color.FromArgb(226, 232, 240), ButtonBorderStyle.Solid);
            foreach (Control ctl in new Control[] { p, lbTitulo, lbValor, lbDetalhe, faixa })
                ctl.Click += (s, e) => c.Abrir();
            return p;
        }

        // ================== Backup e Sobre ==================

        private void FazerBackup()
        {
            if (!TemAcesso(Master)) return;
            try
            {
                Cursor = Cursors.WaitCursor;
                string arquivo = BackupService.FazerBackup();
                Auditoria.Registrar("BACKUP", null, null, arquivo);
                Ui.Info("Backup criado com sucesso:\n" + arquivo);
            }
            catch (Exception ex) { Ui.Erro("Erro ao fazer o backup: " + ex.Message); }
            finally { Cursor = Cursors.Default; }
        }

        private void RestaurarBackup()
        {
            if (!TemAcesso(Master)) return;
            using (var ofd = new OpenFileDialog { Title = "Escolha o backup a restaurar", Filter = "Banco do Biblion (*.db)|*.db", InitialDirectory = BackupService.PastaBackup })
            {
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                if (!Ui.Confirmar("ATENÇÃO: todos os dados atuais serão substituídos pelos dados do backup escolhido.\n\n" +
                                  "Uma cópia de segurança do banco atual será feita antes.\nO sistema será reiniciado em seguida.\n\nDeseja continuar?"))
                    return;
                try
                {
                    Cursor = Cursors.WaitCursor;
                    string seguranca = BackupService.Restaurar(ofd.FileName);
                    Auditoria.Registrar("RESTAURAR", null, null, ofd.FileName);
                    Ui.Info("Backup restaurado!\nCópia do banco anterior: " + seguranca + "\n\nO sistema será reiniciado.");
                    Globais.logado = false;
                    Application.Restart();
                }
                catch (Exception ex) { Ui.Erro("Erro ao restaurar: " + ex.Message); }
                finally { Cursor = Cursors.Default; }
            }
        }

        private void Sobre()
        {
            Ui.Info($"Biblion {Globais.versao}\nSistema de gestão para livrarias e bibliotecas.\n\n" +
                    "Cadastros, empréstimos, reservas, multas, vendas, estoque, consignações,\nfinanceiro, relatórios e backup.\n\n" +
                    "Banco de dados: " + BackupService.ArquivoBanco + "\n\n" +
                    "https://github.com/PauloHenriqueXD/Biblion2");
        }

        // ================== Itens que vieram do Designer ==================

        private void Principal_FormClosed(object sender, FormClosedEventArgs e)
        {
            Globais.logado = false;
            Application.Exit();
        }

        private void sairToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            Globais.logado = false;
            Application.Exit();
        }

        private void usuáriosToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            AbreForm(Master, new F_Usuarios());
        }

        private void clientesToolStripMenuItem2_Click(object sender, EventArgs e)
        {
            AbreForm(Basico, new F_Clientes());
        }

        private void estadosToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            AbreForm(Basico, new F_Estados());
        }

        private void cidadesToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            AbreForm(Basico, new F_Cidades());
        }

        private void clientesToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            AbreForm(Basico, new F_Livros());
        }

        private void consignacoesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbreForm(Basico, new F_Consignacoes());
        }
    }
}
