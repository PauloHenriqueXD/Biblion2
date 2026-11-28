using Newtonsoft.Json.Linq;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;

namespace Biblion.Services
{
    public class DadosIsbn
    {
        public string Isbn, Titulo, Autores, Editora, Descricao, Categoria, Idioma, UrlCapa, Fonte;
        public DateTime? DataPublicacao;
        public int Paginas;
    }

    /// <summary>
    /// Busca os dados de um livro pelo ISBN: primeiro na BrasilAPI (boa para livros nacionais),
    /// depois no Google Books. Não precisa de chave de API.
    /// </summary>
    public static class IsbnService
    {
        static IsbnService()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }

        public static string Normalizar(string isbn) => new string((isbn ?? "").Where(c => char.IsDigit(c) || c == 'X' || c == 'x').ToArray()).ToUpperInvariant();

        public static bool Valido(string isbn)
        {
            isbn = Normalizar(isbn);
            if (isbn.Length == 10)
            {
                int soma = 0;
                for (int i = 0; i < 10; i++)
                {
                    char c = isbn[i];
                    int v = c == 'X' && i == 9 ? 10 : char.IsDigit(c) ? c - '0' : -1;
                    if (v < 0) return false;
                    soma += v * (10 - i);
                }
                return soma % 11 == 0;
            }
            if (isbn.Length == 13 && isbn.All(char.IsDigit))
            {
                int soma = 0;
                for (int i = 0; i < 13; i++) soma += (isbn[i] - '0') * (i % 2 == 0 ? 1 : 3);
                return soma % 10 == 0;
            }
            return false;
        }

        /// <summary>Retorna os dados ou null se não encontrou. Lança exceção em caso de falha de rede.</summary>
        public static DadosIsbn Buscar(string isbn)
        {
            isbn = Normalizar(isbn);
            if (isbn.Length != 10 && isbn.Length != 13) throw new ApplicationException("Informe um ISBN com 10 ou 13 dígitos.");

            Exception ultimoErro = null;
            try
            {
                var d = BuscarBrasilApi(isbn);
                if (d != null) return d;
            }
            catch (Exception ex) { ultimoErro = ex; }

            try
            {
                var d = BuscarGoogle(isbn);
                if (d != null) return d;
            }
            catch (Exception ex) { ultimoErro = ex; }

            if (ultimoErro != null && !(ultimoErro is WebException w && (w.Response as HttpWebResponse)?.StatusCode == HttpStatusCode.NotFound))
                throw new ApplicationException("Não foi possível consultar o ISBN: " + ultimoErro.Message, ultimoErro);
            return null;
        }

        private static string Baixar(string url)
        {
            using (var wc = new WebClient { Encoding = Encoding.UTF8 })
            {
                wc.Headers[HttpRequestHeader.UserAgent] = "Biblion/2.1";
                return wc.DownloadString(url);
            }
        }

        public static DadosIsbn LerBrasilApi(string json)
        {
            var o = JObject.Parse(json);
            if (o["title"] == null) return null;
            var d = new DadosIsbn
            {
                Fonte = "BrasilAPI",
                Isbn = (string)o["isbn"],
                Titulo = Juntar((string)o["title"], (string)o["subtitle"]),
                Autores = string.Join(", ", (o["authors"] as JArray)?.Select(a => (string)a) ?? Enumerable.Empty<string>()),
                Editora = (string)o["publisher"],
                Descricao = (string)o["synopsis"],
                Categoria = string.Join(", ", (o["subjects"] as JArray)?.Select(a => (string)a).Take(3) ?? Enumerable.Empty<string>()),
                Idioma = (string)o["language"],
                UrlCapa = (string)o["cover_url"],
                Paginas = (int?)o["page_count"] ?? 0,
                DataPublicacao = Data((string)o["year"])
            };
            return d;
        }

        public static DadosIsbn LerGoogle(string json)
        {
            var o = JObject.Parse(json);
            var item = (o["items"] as JArray)?.FirstOrDefault();
            var v = item?["volumeInfo"];
            if (v == null) return null;
            return new DadosIsbn
            {
                Fonte = "Google Books",
                Titulo = Juntar((string)v["title"], (string)v["subtitle"]),
                Autores = string.Join(", ", (v["authors"] as JArray)?.Select(a => (string)a) ?? Enumerable.Empty<string>()),
                Editora = (string)v["publisher"],
                Descricao = (string)v["description"],
                Categoria = string.Join(", ", (v["categories"] as JArray)?.Select(a => (string)a) ?? Enumerable.Empty<string>()),
                Idioma = (string)v["language"],
                UrlCapa = ((string)v["imageLinks"]?["thumbnail"])?.Replace("http://", "https://"),
                Paginas = (int?)v["pageCount"] ?? 0,
                DataPublicacao = Data((string)v["publishedDate"])
            };
        }

        private static DadosIsbn BuscarBrasilApi(string isbn)
        {
            try
            {
                var d = LerBrasilApi(Baixar("https://brasilapi.com.br/api/isbn/v1/" + isbn));
                if (d != null && string.IsNullOrEmpty(d.Isbn)) d.Isbn = isbn;
                return d;
            }
            catch (WebException ex) when ((ex.Response as HttpWebResponse)?.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        private static DadosIsbn BuscarGoogle(string isbn)
        {
            var d = LerGoogle(Baixar("https://www.googleapis.com/books/v1/volumes?q=isbn:" + isbn));
            if (d != null) d.Isbn = isbn;
            return d;
        }

        /// <summary>Baixa a capa para um arquivo temporário (a tela de livros copia para a pasta img ao gravar).</summary>
        public static string BaixarCapa(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            string ext = url.ToLowerInvariant().Contains(".png") ? ".png" : ".jpg";
            string destino = Path.Combine(Path.GetTempPath(), "biblion_capa_" + Guid.NewGuid().ToString("N") + ext);
            using (var wc = new WebClient())
            {
                wc.Headers[HttpRequestHeader.UserAgent] = "Biblion/2.1";
                wc.DownloadFile(url, destino);
            }
            return new FileInfo(destino).Length > 0 ? destino : null;
        }

        private static string Juntar(string titulo, string subtitulo) =>
            string.IsNullOrWhiteSpace(subtitulo) ? titulo : $"{titulo}: {subtitulo}";

        private static DateTime? Data(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;
            string[] formatos = { "yyyy-MM-dd", "yyyy-MM", "yyyy" };
            if (DateTime.TryParseExact(texto.Trim(), formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d)) return d;
            return null;
        }
    }
}
