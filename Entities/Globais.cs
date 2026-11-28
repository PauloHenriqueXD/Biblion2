using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;
using System.Data.SQLite;
using System.Windows.Forms;
using Biblion.DAL;
using System.Drawing;

namespace Biblion.Entities
{
    class Globais
    {
        public static string versao = "2.1";
        public static Boolean logado = false;
        public static int nivel = 0; //0=basico - 1=Gerente - 2=Master
        public static int usuarioId = 0;
        public static string usuarioLogin = "";
        public static string usuarioNome = "";
        public static string caminho = AppDomain.CurrentDomain.BaseDirectory;
        public static string nomeBanco = "bd_biblion.db";

        // Antes o caminho do banco estava fixo (C:\Users\ph_ma\...), o que fazia o sistema
        // quebrar em qualquer outro computador. Agora ele é localizado a partir da pasta do executável.
        public static string caminhoBanco = LocalizarPastaBanco();

        /// <summary>
        /// Procura a pasta "bd" contendo o banco, começando na pasta do executável e subindo
        /// os diretórios pais (ex.: bin\Debug -> raiz do projeto). Assim, ao rodar pelo
        /// Visual Studio, é usado o banco da pasta "bd" do projeto.
        /// </summary>
        private static string LocalizarPastaBanco()
        {
            var dir = new System.IO.DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null)
            {
                string pastaBd = System.IO.Path.Combine(dir.FullName, "bd");
                if (System.IO.File.Exists(System.IO.Path.Combine(pastaBd, nomeBanco)))
                {
                    return pastaBd + System.IO.Path.DirectorySeparatorChar;
                }
                dir = dir.Parent;
            }

            // Não encontrou: usa a pasta "bd" ao lado do executável
            return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "bd") + System.IO.Path.DirectorySeparatorChar;
        }

        /// <summary>
        /// Converte o caminho de imagem salvo no banco (relativo à pasta do executável, ex.: "img\abc.png",
        /// ou absoluto em registros antigos) em um caminho completo.
        /// </summary>
        public static string CaminhoCompletoImagem(string caminhoSalvo)
        {
            if (string.IsNullOrWhiteSpace(caminhoSalvo)) return null;
            return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, caminhoSalvo);
        }

        public static int gerarNovoID(string tabela)
        {
            using (var conexao = new Conexao())
            {
                int id = 0;

                // Obs.: "tabela" vem sempre do próprio código (nunca do usuário), por isso a concatenação é segura aqui.
                string queryBusca = "Select COALESCE(Max(id),0) As 'id' from " + tabela;
                using (var comandoBusca = conexao.CriarComando(queryBusca))
                using (var reader = comandoBusca.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        id = Convert.ToInt32(reader["id"]) + 1;
                    }
                    return id;
                }
            }
        }

        // Move a linha atual da grid para o índice informado (se existir).
        // Usar CurrentCell move a seleção corretamente, sem deixar várias linhas selecionadas.
        private static void SelecionarLinha(DataGridView dgv, int indice)
        {
            if (dgv == null || dgv.Rows.Count == 0) return;
            if (indice < 0 || indice >= dgv.Rows.Count) return;

            dgv.CurrentCell = dgv.Rows[indice].Cells[0];
            dgv.Rows[indice].Selected = true;
        }

        private static int LinhaAtual(DataGridView dgv)
        {
            return dgv.CurrentRow != null ? dgv.CurrentRow.Index : -1;
        }

        public static void primeiro(DataGridView dgv)
        {
            SelecionarLinha(dgv, 0);
        }

        public static void ultimo(DataGridView dgv)
        {
            SelecionarLinha(dgv, dgv.Rows.Count - 1);
        }

        public static void anterior(DataGridView dgv)
        {
            int atual = LinhaAtual(dgv);
            if (atual > 0)
            {
                SelecionarLinha(dgv, atual - 1);
            }
        }

        public static void proximo(DataGridView dgv)
        {
            int atual = LinhaAtual(dgv);
            if (atual < dgv.Rows.Count - 1)
            {
                SelecionarLinha(dgv, atual + 1);
            }
        }

        public static void MoverParaProximaAba(TabControl tabControl)
        {
            if (tabControl == null) return;

            if (tabControl.SelectedIndex < tabControl.TabCount - 1)
            {
                tabControl.SelectedIndex++;
            }
        }

        public static void MoverParaAbaAnterior(TabControl tabControl)
        {
            if (tabControl == null) return;

            if (tabControl.SelectedIndex > 0)
            {
                tabControl.SelectedIndex--;
            }
        }

        public static void ControleDeKeys(DataGridView dgv, TabControl tbc_control, KeyEventArgs e, string tipoAcao)
        {
            // Antes era (tipoAcao == ""), mas após Gravar/Cancelar os forms definem tipoAcao = null,
            // e as setas paravam de funcionar. Agora vale para "" e null (nenhuma ação em andamento).
            if (string.IsNullOrEmpty(tipoAcao))
            {
                int tecla = e.KeyValue;
                switch (tecla)
                {
                    case 40: //baixo
                        Globais.proximo(dgv);
                        break;
                    case 38: //cima
                        Globais.anterior(dgv);
                        break;
                    case 39: //direita
                        Globais.MoverParaProximaAba(tbc_control); // Usando a classe global
                        e.Handled = true;
                        break;
                    case 37: //esquerda
                        Globais.MoverParaAbaAnterior(tbc_control); // Usando a classe global
                        e.Handled = true;
                        break;
                }
            }
        }

        public static void ConfiguraBotoes(string tipoAcao, List<Button> botoes, params ToolStripButton[] tsm_buttons)
        {
            try
            {
                if (!string.IsNullOrEmpty(tipoAcao))
                {
                    foreach (var btn in botoes)
                    {
                        btn.Enabled = true;
                    }
                    foreach (var btn in tsm_buttons)
                    {
                        btn.Enabled = false;
                    }
                }
                else
                {
                    foreach (var btn in botoes)
                    {
                        btn.Enabled = false;
                    }
                    foreach (var btn in tsm_buttons)
                    {
                        btn.Enabled = true;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro configurar Botões: " + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public static void justNumbers(KeyPressEventArgs e)
        {
            // Permitir apenas números e teclas de controle (Backspace)
            if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar))
            {
                e.Handled = true; // Bloqueia a entrada
            }
        }

    }
}
