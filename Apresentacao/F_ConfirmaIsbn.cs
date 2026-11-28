using Biblion.Services;
using System.Drawing;
using System.Windows.Forms;

namespace Biblion.Apresentacao
{
    /// <summary>
    /// Mostra o livro encontrado pelo ISBN (capa, título, autores, editora e fonte) para o usuário
    /// confirmar antes de preencher o cadastro. Assim um dado errado da origem é percebido na hora.
    /// </summary>
    public class F_ConfirmaIsbn : Form
    {
        public F_ConfirmaIsbn(DadosIsbn d, bool substituiDados)
        {
            Text = "Livro encontrado pelo ISBN";
            Icon = Ui.IconeSistema();
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = MinimizeBox = false;
            ClientSize = new Size(560, 300);

            var capa = new PictureBox
            {
                Location = new Point(14, 14),
                Size = new Size(150, 220),
                SizeMode = PictureBoxSizeMode.Zoom,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.WhiteSmoke
            };
            if (!string.IsNullOrWhiteSpace(d.UrlCapa))
            {
                capa.WaitOnLoad = false;
                capa.LoadAsync(d.UrlCapa);
            }
            Controls.Add(capa);

            var titulo = new Label
            {
                Text = d.Titulo,
                Location = new Point(178, 14),
                Size = new Size(368, 48),
                Font = new Font(Font.FontFamily, 11f, FontStyle.Bold)
            };
            Controls.Add(titulo);

            string Linha(string rotulo, string valor) => string.IsNullOrWhiteSpace(valor) ? $"{rotulo}: (não informado)" : $"{rotulo}: {valor}";
            var detalhes = new Label
            {
                Location = new Point(178, 66),
                Size = new Size(368, 150),
                Text = string.Join("\n", new[]
                {
                    Linha("ISBN", d.Isbn),
                    Linha("Autor(es)", d.Autores),
                    Linha("Editora", d.Editora),
                    Linha("Publicação", d.DataPublicacao?.Year.ToString()),
                    Linha("Páginas", d.Paginas > 0 ? d.Paginas.ToString() : null),
                    Linha("Idioma", d.Idioma),
                    "",
                    "Fonte: " + d.Fonte
                })
            };
            Controls.Add(detalhes);

            var aviso = new Label
            {
                Location = new Point(178, 214),
                Size = new Size(368, 32),
                ForeColor = Color.DimGray,
                Text = substituiDados
                    ? "Confira se é o livro certo. Os dados já digitados serão substituídos."
                    : "Confira se é o livro certo antes de usar os dados."
            };
            Controls.Add(aviso);

            var usar = new Button { Text = "Usar estes dados", Location = new Point(300, 256), Size = new Size(130, 30), DialogResult = DialogResult.OK };
            var cancelar = new Button { Text = "Cancelar", Location = new Point(436, 256), Size = new Size(110, 30), DialogResult = DialogResult.Cancel };
            Controls.Add(usar);
            Controls.Add(cancelar);
            AcceptButton = usar;
            CancelButton = cancelar;
        }
    }
}
