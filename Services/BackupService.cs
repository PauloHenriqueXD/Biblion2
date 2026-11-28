using Biblion.DAL;
using Biblion.Entities;
using System;
using System.Data.SQLite;
using System.IO;
using System.Linq;

namespace Biblion.Services
{
    /// <summary>
    /// Backup do banco SQLite usando a API de backup online do próprio SQLite
    /// (cópia consistente mesmo com o banco aberto). Os arquivos ficam em bd\backup.
    /// </summary>
    public static class BackupService
    {
        public static string ArquivoBanco => Path.Combine(Globais.caminhoBanco, Globais.nomeBanco);

        public static string PastaBackup
        {
            get
            {
                string pasta = Path.Combine(Globais.caminhoBanco, "backup");
                Directory.CreateDirectory(pasta);
                return pasta;
            }
        }

        public static string FazerBackup(string sufixo = "")
        {
            string destino = Path.Combine(PastaBackup, $"bd_biblion_{DateTime.Now:yyyyMMdd_HHmmss}{sufixo}.db");
            using (var origem = new SQLiteConnection($"Data Source={ArquivoBanco};Version=3;"))
            using (var copia = new SQLiteConnection($"Data Source={destino};Version=3;"))
            {
                origem.Open();
                copia.Open();
                origem.BackupDatabase(copia, "main", "main", -1, null, 0);
            }
            LimparAntigos();
            return destino;
        }

        /// <summary>Faz o backup automático (no máximo um por dia), se estiver habilitado nas configurações.</summary>
        public static string BackupAutomatico()
        {
            if (!Configuracao.Booleano("backup_automatico")) return null;
            string hoje = DateTime.Now.ToString("yyyyMMdd");
            bool jaFeito = Directory.GetFiles(PastaBackup, $"bd_biblion_{hoje}_*.db").Any(f => !f.EndsWith("_antes_restauracao.db"));
            return jaFeito ? null : FazerBackup();
        }

        public static void LimparAntigos()
        {
            int manter = Math.Max(1, Configuracao.Inteiro("backup_manter", 10));
            var antigos = new DirectoryInfo(PastaBackup).GetFiles("bd_biblion_*.db")
                .OrderByDescending(f => f.Name).Skip(manter);
            foreach (var f in antigos)
            {
                try { f.Delete(); } catch { /* arquivo em uso: tenta na próxima vez */ }
            }
        }

        /// <summary>
        /// Restaura um backup sobre o banco atual. Antes faz uma cópia de segurança do banco atual.
        /// Depois de restaurar, o sistema precisa ser reiniciado.
        /// </summary>
        public static string Restaurar(string arquivoBackup)
        {
            if (!File.Exists(arquivoBackup)) throw new FileNotFoundException("Arquivo de backup não encontrado.", arquivoBackup);

            // confere se é um banco SQLite válido do Biblion
            using (var teste = new SQLiteConnection($"Data Source={arquivoBackup};Version=3;Read Only=True;"))
            {
                teste.Open();
                using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'tbusuarios'", teste))
                {
                    if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                        throw new ApplicationException("O arquivo escolhido não é um banco de dados do Biblion.");
                }
            }

            string seguranca = FazerBackup("_antes_restauracao");
            SQLiteConnection.ClearAllPools();
            using (var origem = new SQLiteConnection($"Data Source={arquivoBackup};Version=3;Read Only=True;"))
            using (var destino = new SQLiteConnection($"Data Source={ArquivoBanco};Version=3;"))
            {
                origem.Open();
                destino.Open();
                origem.BackupDatabase(destino, "main", "main", -1, null, 0);
            }
            return seguranca;
        }
    }
}
