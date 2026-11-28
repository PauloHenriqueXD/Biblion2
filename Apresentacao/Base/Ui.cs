using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Biblion.Apresentacao
{
    /// <summary>Pequenos utilitários de tela usados pelos módulos novos.</summary>
    internal static class Ui
    {
        public static readonly CultureInfo ptBR = new CultureInfo("pt-BR");

        /// <summary>Preenche um ComboBox com pares (valor, texto). Se "textoVazio" for informado, adiciona uma opção vazia (valor 0).</summary>
        public static void PreencherCombo<TChave>(ComboBox cb, IEnumerable<KeyValuePair<TChave, string>> itens, string textoVazio = null)
        {
            var lista = new List<KeyValuePair<TChave, string>>();
            if (textoVazio != null) lista.Add(new KeyValuePair<TChave, string>(default(TChave), textoVazio));
            lista.AddRange(itens);
            cb.DataSource = null;
            cb.DisplayMember = "Value";
            cb.ValueMember = "Key";
            cb.DataSource = new BindingSource(lista, null);
        }

        public static void PreencherCombo(ComboBox cb, DataTable tabela, string colunaId, string colunaTexto, string textoVazio = null)
        {
            PreencherCombo(cb, tabela.AsEnumerable().Select(r => new KeyValuePair<int, string>(Convert.ToInt32(r[colunaId]), r[colunaTexto].ToString())), textoVazio);
        }

        public static Dictionary<string, string> Opcoes(params string[] paresChaveTexto)
        {
            var d = new Dictionary<string, string>();
            for (int i = 0; i < paresChaveTexto.Length; i += 2) d.Add(paresChaveTexto[i], paresChaveTexto[i + 1]);
            return d;
        }

        public static int ValorInt(ComboBox cb) => cb.SelectedValue is int v ? v : 0;

        public static string ValorTexto(ComboBox cb) => cb.SelectedValue?.ToString() ?? "";

        public static void Aviso(string msg) => MessageBox.Show(msg, "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static void Erro(string msg) => MessageBox.Show(msg, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);

        public static void Info(string msg) => MessageBox.Show(msg, "Biblion", MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static bool Confirmar(string msg) =>
            MessageBox.Show(msg, "Confirmação", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

        public static string Moeda(decimal v) => v.ToString("C", ptBR);

        /// <summary>Formata uma grid: colunas com "Id" estreitas, valores com 2 casas e datas ISO como dd/MM/yyyy.</summary>
        public static void FormatarGrid(DataGridView dgv)
        {
            foreach (DataGridViewColumn col in dgv.Columns)
            {
                string n = col.Name.ToLowerInvariant();
                if (n == "id" || n == "nº") col.FillWeight = 35;
                if (n.Contains("r$") || n.StartsWith("valor") || n.StartsWith("total") || n.StartsWith("multa") || n.StartsWith("preço") || n.StartsWith("subtotal") || n.StartsWith("desconto"))
                {
                    col.DefaultCellStyle.Format = "N2";
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }
        }

        /// <summary>Exporta uma grid para CSV (separador ";" para abrir direto no Excel em português).</summary>
        public static void ExportarCsv(DataGridView dgv, string nomeSugerido)
        {
            using (var sfd = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = nomeSugerido + ".csv" })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;

                var sb = new StringBuilder();
                var colunas = dgv.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).OrderBy(c => c.DisplayIndex).ToList();
                sb.AppendLine(string.Join(";", colunas.Select(c => Csv(c.HeaderText))));
                foreach (DataGridViewRow row in dgv.Rows)
                {
                    sb.AppendLine(string.Join(";", colunas.Select(c => Csv(row.Cells[c.Index].FormattedValue?.ToString()))));
                }
                File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));
                Info("Arquivo exportado com sucesso!");
            }
        }

        private static string Csv(string valor)
        {
            valor = valor ?? "";
            return valor.Contains(";") || valor.Contains("\"") || valor.Contains("\n") ? "\"" + valor.Replace("\"", "\"\"") + "\"" : valor;
        }

        /// <summary>Cria um DataGridView somente leitura no estilo das outras telas.</summary>
        public static DataGridView NovaGrid()
        {
            var dgv = new DataGridView
            {
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                Dock = DockStyle.Fill,
                EnableHeadersVisualStyles = false,
                MultiSelect = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = SystemColors.AppWorkspace
            };
            dgv.ColumnHeadersDefaultCellStyle.BackColor = SystemColors.Control;
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = SystemColors.Control;
            dgv.ColumnHeadersDefaultCellStyle.SelectionForeColor = SystemColors.WindowText;
            return dgv;
        }

        public static Icon IconeSistema()
        {
            // Reaproveita o mesmo ícone das telas existentes
            try { return new System.ComponentModel.ComponentResourceManager(typeof(F_Livros)).GetObject("$this.Icon") as Icon; }
            catch { return null; }
        }
    }
}
