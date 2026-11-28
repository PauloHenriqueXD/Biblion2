using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Biblion
{
    internal static class Program
    {
        /// <summary>
        /// Ponto de entrada principal para o aplicativo.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Cria/atualiza as tabelas dos módulos novos (bancos antigos continuam funcionando)
            try
            {
                Biblion.DAL.Esquema.Garantir();
                ConsignacaoController.GarantirTabelas();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Não foi possível preparar o banco de dados:\n" + ex.Message + "\n\nBanco: " +
                    Biblion.Entities.Globais.caminhoBanco + Biblion.Entities.Globais.nomeBanco,
                    "Biblion", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Backup automático (no máximo um por dia)
            try
            {
                Biblion.Services.BackupService.BackupAutomatico();
            }
            catch (Exception ex)
            {
                MessageBox.Show("O backup automático falhou: " + ex.Message, "Biblion", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            Application.Run(new Form1());
        }
    }
}
