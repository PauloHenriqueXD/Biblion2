using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Biblion.Apresentacao
{
    /// <summary>
    /// Janela de diálogo montada por código, para pedir alguns dados ao usuário sem precisar criar um form novo.
    /// Exemplo:
    ///   var d = new F_Dialogo("Entrada de estoque");
    ///   var qtd = d.Numero("Quantidade", 1, 1, 9999);
    ///   if (d.ShowDialog() == DialogResult.OK) { ... qtd.Value ... }
    /// </summary>
    public class F_Dialogo : Form
    {
        private readonly FlowLayoutPanel painel;
        private readonly List<Func<string>> validacoes = new List<Func<string>>();
        private const int Largura = 380;

        public F_Dialogo(string titulo)
        {
            Text = titulo;
            Icon = Ui.IconeSistema();
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(10);

            painel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill
            };
            Controls.Add(painel);

            Shown += (s, e) =>
            {
                // botões sempre ao final
                var botoes = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Width = Largura, Height = 36, Margin = new Padding(0, 10, 0, 0) };
                var ok = new Button { Text = "OK", Width = 90, Height = 28 };
                var cancelar = new Button { Text = "Cancelar", Width = 90, Height = 28, DialogResult = DialogResult.Cancel };
                ok.Click += (s2, e2) =>
                {
                    foreach (var v in validacoes)
                    {
                        string erro = v();
                        if (!string.IsNullOrEmpty(erro)) { Ui.Aviso(erro); return; }
                    }
                    DialogResult = DialogResult.OK;
                };
                botoes.Controls.Add(cancelar);
                botoes.Controls.Add(ok);
                painel.Controls.Add(botoes);
                AcceptButton = ok;
                CancelButton = cancelar;
            };
        }

        private T Adicionar<T>(string rotulo, T controle) where T : Control
        {
            painel.Controls.Add(new Label { Text = rotulo, AutoSize = true, Margin = new Padding(0, 6, 0, 2) });
            controle.Width = Largura;
            painel.Controls.Add(controle);
            return controle;
        }

        public void Texto(string mensagem)
        {
            painel.Controls.Add(new Label { Text = mensagem, AutoSize = true, MaximumSize = new Size(Largura, 0), Font = new Font(Font, FontStyle.Bold), Margin = new Padding(0, 4, 0, 4) });
        }

        public TextBox CampoTexto(string rotulo, string valor = "", bool obrigatorio = false, bool senha = false)
        {
            var tb = Adicionar(rotulo, new TextBox { Text = valor, UseSystemPasswordChar = senha });
            if (obrigatorio) validacoes.Add(() => tb.Text.Trim() == "" ? $"Preencha o campo \"{rotulo}\"." : null);
            return tb;
        }

        public NumericUpDown Numero(string rotulo, decimal valor, decimal minimo, decimal maximo, int casasDecimais = 0)
        {
            var n = new NumericUpDown { Minimum = minimo, Maximum = maximo, DecimalPlaces = casasDecimais, ThousandsSeparator = true };
            n.Value = Math.Min(Math.Max(valor, minimo), maximo);
            return Adicionar(rotulo, n);
        }

        public DateTimePicker Data(string rotulo, DateTime valor)
        {
            return Adicionar(rotulo, new DateTimePicker { Format = DateTimePickerFormat.Short, Value = valor });
        }

        public ComboBox Combo<TChave>(string rotulo, IEnumerable<KeyValuePair<TChave, string>> itens, string textoVazio = null)
        {
            var cb = Adicionar(rotulo, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
            Ui.PreencherCombo(cb, itens, textoVazio);
            return cb;
        }

        public CheckBox Opcao(string texto, bool marcado)
        {
            var ck = new CheckBox { Text = texto, Checked = marcado, AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
            painel.Controls.Add(ck);
            return ck;
        }

        /// <summary>Validação extra executada ao clicar em OK; retorne a mensagem de erro ou null.</summary>
        public void Validar(Func<string> validacao) => validacoes.Add(validacao);
    }
}
