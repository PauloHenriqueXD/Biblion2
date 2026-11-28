using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Biblion.Apresentacao
{
    /// <summary>Relatórios gerenciais com filtro de período e exportação para CSV (Excel).</summary>
    public class F_Relatorios : Form
    {
        private readonly ComboBox cb_relatorio;
        private readonly DateTimePicker dtp_de, dtp_ate;
        private readonly Label lb_periodo, lb_resumo;
        private readonly DataGridView dgv;

        public F_Relatorios(string relatorioInicial = null)
        {
            Text = "Relatórios";
            Icon = Ui.IconeSistema();
            ClientSize = new Size(1000, 600);
            StartPosition = FormStartPosition.CenterScreen;

            var topo = new Panel { Dock = DockStyle.Top, Height = 44 };
            topo.Controls.Add(new Label { Text = "Relatório:", AutoSize = true, Location = new Point(8, 15) });
            cb_relatorio = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(68, 11), Width = 330 };
            lb_periodo = new Label { Text = "Período:", AutoSize = true, Location = new Point(410, 15) };
            dtp_de = new DateTimePicker { Format = DateTimePickerFormat.Short, Location = new Point(462, 11), Width = 100, Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1) };
            dtp_ate = new DateTimePicker { Format = DateTimePickerFormat.Short, Location = new Point(568, 11), Width = 100, Value = DateTime.Today };
            var btnGerar = new Button { Text = "Gerar", Location = new Point(680, 9), Size = new Size(80, 26) };
            var btnCsv = new Button { Text = "Exportar CSV", Location = new Point(766, 9), Size = new Size(100, 26) };
            var btnSair = new Button { Text = "Sair", Location = new Point(872, 9), Size = new Size(80, 26) };
            topo.Controls.AddRange(new Control[] { cb_relatorio, lb_periodo, dtp_de, dtp_ate, btnGerar, btnCsv, btnSair });

            dgv = Ui.NovaGrid();
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            dgv.DataBindingComplete += (s, e) => Ui.FormatarGrid(dgv);

            var rodape = new Panel { Dock = DockStyle.Bottom, Height = 22, BorderStyle = BorderStyle.Fixed3D };
            lb_resumo = new Label { AutoSize = true, Location = new Point(3, 2) };
            rodape.Controls.Add(lb_resumo);

            Controls.Add(dgv);
            Controls.Add(topo);
            Controls.Add(rodape);

            Ui.PreencherCombo(cb_relatorio, RelatorioController.Relatorios.Select(r => new KeyValuePair<string, string>(r.Codigo, r.Nome)));
            cb_relatorio.SelectedValueChanged += (s, e) => { AjustarPeriodo(); Gerar(); };
            btnGerar.Click += (s, e) => Gerar();
            btnCsv.Click += (s, e) =>
            {
                if (dgv.Rows.Count == 0) { Ui.Aviso("Gere um relatório com resultados antes de exportar."); return; }
                Ui.ExportarCsv(dgv, Ui.ValorTexto(cb_relatorio).ToLowerInvariant() + "_" + DateTime.Today.ToString("yyyyMMdd"));
            };
            btnSair.Click += (s, e) => Close();
            CancelButton = btnSair;

            Load += (s, e) =>
            {
                if (relatorioInicial != null) cb_relatorio.SelectedValue = relatorioInicial;
                AjustarPeriodo();
                Gerar();
            };
        }

        private RelatorioController.Relatorio Atual => RelatorioController.Obter(Ui.ValorTexto(cb_relatorio));

        private void AjustarPeriodo()
        {
            bool usa = Atual?.UsaPeriodo == true;
            lb_periodo.Enabled = dtp_de.Enabled = dtp_ate.Enabled = usa;
        }

        private void Gerar()
        {
            var r = Atual;
            if (r == null) return;
            if (dtp_ate.Value.Date < dtp_de.Value.Date) { Ui.Aviso("A data final não pode ser anterior à inicial."); return; }
            try
            {
                Cursor = Cursors.WaitCursor;
                DataTable t = r.Gerar(dtp_de.Value.Date, dtp_ate.Value.Date);
                dgv.DataSource = t;
                lb_resumo.Text = $"{t.Rows.Count} registro(s)" + Totais(t);
            }
            catch (Exception ex)
            {
                Ui.Erro("Erro ao gerar o relatório: " + ex.Message);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        /// <summary>Soma as colunas de valor (Valor, Total, Multa...) para mostrar no rodapé.</summary>
        private static string Totais(DataTable t)
        {
            var partes = new List<string>();
            foreach (DataColumn c in t.Columns)
            {
                string n = c.ColumnName.ToLowerInvariant();
                bool valor = n.StartsWith("valor") || n.StartsWith("total") || n.StartsWith("multa") || n == "entradas" || n == "saídas" || n == "saldo" && t.Columns.Contains("Entradas");
                if (!valor) continue;
                decimal soma = 0;
                foreach (DataRow row in t.Rows)
                    if (row[c] != DBNull.Value && decimal.TryParse(Convert.ToString(row[c], System.Globalization.CultureInfo.InvariantCulture),
                        System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal v)) soma += v;
                partes.Add($"{c.ColumnName}: {Ui.Moeda(soma)}");
            }
            return partes.Count > 0 ? "   |   " + string.Join("   ", partes) : "";
        }
    }
}
