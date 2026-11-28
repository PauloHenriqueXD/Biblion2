using System;
using System.Data;
using System.Data.SQLite;
using System.Globalization;

namespace Biblion.DAL
{
    /// <summary>
    /// Atalhos para acessar o banco com menos código repetido.
    /// Os parâmetros são passados em pares: Banco.Consultar("... WHERE id = @id", "@id", 10).
    /// Datas viram texto ISO (yyyy-MM-dd), decimais viram double e null vira NULL.
    /// </summary>
    internal static class Banco
    {
        public const string FormatoData = "yyyy-MM-dd";
        public const string FormatoDataHora = "yyyy-MM-dd HH:mm:ss";

        public static DataTable Consultar(string sql, params object[] parametros)
        {
            using (var conexao = new Conexao())
            using (var cmd = conexao.CriarComando(sql))
            {
                AdicionarParametros(cmd, parametros);
                using (var reader = cmd.ExecuteReader())
                {
                    return Banco.CarregarTabela(reader);
                }
            }
        }

        public static int Executar(string sql, params object[] parametros)
        {
            using (var conexao = new Conexao())
            using (var cmd = conexao.CriarComando(sql))
            {
                AdicionarParametros(cmd, parametros);
                return cmd.ExecuteNonQuery();
            }
        }

        public static object Escalar(string sql, params object[] parametros)
        {
            using (var conexao = new Conexao())
            using (var cmd = conexao.CriarComando(sql))
            {
                AdicionarParametros(cmd, parametros);
                object valor = cmd.ExecuteScalar();
                return valor == DBNull.Value ? null : valor;
            }
        }

        /// <summary>Executa várias operações em uma transação: ou grava tudo, ou nada.</summary>
        public static void Transacao(Action<Transacao> acao)
        {
            using (var conexao = new Conexao())
            {
                SQLiteConnection con = conexao.Conectar();
                using (SQLiteTransaction tx = con.BeginTransaction())
                {
                    acao(new Transacao(con, tx));
                    tx.Commit();
                }
            }
        }

        public static int ProximoId(string tabela, Transacao t = null)
        {
            string sql = "SELECT COALESCE(MAX(id), 0) + 1 FROM " + tabela; // tabela vem sempre do código
            object v = t != null ? t.Escalar(sql) : Escalar(sql);
            return Convert.ToInt32(v);
        }

        /// <summary>
        /// Monta o DataTable manualmente. O DataTable.Load() do SQLite copia as restrições (UNIQUE/PK) das
        /// tabelas de origem e falha em consultas com JOIN que repetem o mesmo id.
        /// </summary>
        internal static DataTable CarregarTabela(SQLiteDataReader reader)
        {
            var tabela = new DataTable();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                string nome = reader.GetName(i);
                while (tabela.Columns.Contains(nome)) nome += "_";
                tabela.Columns.Add(nome, typeof(object));
            }
            var valores = new object[reader.FieldCount];
            while (reader.Read())
            {
                reader.GetValues(valores);
                tabela.Rows.Add(valores);
            }
            return tabela;
        }

        internal static void AdicionarParametros(SQLiteCommand cmd, object[] parametros)
        {
            if (parametros == null) return;
            if (parametros.Length % 2 != 0)
                throw new ArgumentException("Os parâmetros devem ser informados em pares (nome, valor).");

            for (int i = 0; i < parametros.Length; i += 2)
            {
                cmd.Parameters.AddWithValue((string)parametros[i], ConverterValor(parametros[i + 1]));
            }
        }

        private static object ConverterValor(object valor)
        {
            if (valor == null) return DBNull.Value;
            if (valor is DateTime d) return d.TimeOfDay == TimeSpan.Zero ? d.ToString(FormatoData) : d.ToString(FormatoDataHora);
            if (valor is decimal m) return (double)m;
            if (valor is bool b) return b ? 1 : 0;
            return valor;
        }

        // ---------- Conversões de leitura ----------

        public static DateTime? LerData(object valor)
        {
            if (valor == null || valor == DBNull.Value) return null;
            if (valor is DateTime dt) return dt;
            string texto = valor.ToString();
            if (texto == "") return null;
            if (DateTime.TryParseExact(texto, new[] { FormatoData, FormatoDataHora }, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d))
                return d;
            if (DateTime.TryParse(texto, out d)) return d;
            return null;
        }

        public static int LerInt(object valor) => valor == null || valor == DBNull.Value ? 0 : Convert.ToInt32(valor);

        public static decimal LerDecimal(object valor) => valor == null || valor == DBNull.Value ? 0m : Math.Round(Convert.ToDecimal(valor), 2);

        public static string LerTexto(object valor) => valor == null || valor == DBNull.Value ? "" : valor.ToString();
    }

    /// <summary>Comandos executados dentro de uma transação aberta por Banco.Transacao.</summary>
    internal class Transacao
    {
        private readonly SQLiteConnection con;
        private readonly SQLiteTransaction tx;

        public Transacao(SQLiteConnection con, SQLiteTransaction tx)
        {
            this.con = con;
            this.tx = tx;
        }

        public int Executar(string sql, params object[] parametros)
        {
            using (var cmd = new SQLiteCommand(sql, con, tx))
            {
                Banco.AdicionarParametros(cmd, parametros);
                return cmd.ExecuteNonQuery();
            }
        }

        public object Escalar(string sql, params object[] parametros)
        {
            using (var cmd = new SQLiteCommand(sql, con, tx))
            {
                Banco.AdicionarParametros(cmd, parametros);
                object v = cmd.ExecuteScalar();
                return v == DBNull.Value ? null : v;
            }
        }

        public DataTable Consultar(string sql, params object[] parametros)
        {
            using (var cmd = new SQLiteCommand(sql, con, tx))
            {
                Banco.AdicionarParametros(cmd, parametros);
                using (var reader = cmd.ExecuteReader())
                {
                    return Banco.CarregarTabela(reader);
                }
            }
        }
    }
}
