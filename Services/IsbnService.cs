using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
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

        /// <summary>Preenche apenas os campos que ainda estão vazios, com dados de outra fonte do MESMO ISBN.</summary>
        public bool Complementar(DadosIsbn outro)
        {
            if (outro == null) return false;
            bool usou = false;
            string Usa(string atual, string novo)
            {
                if (string.IsNullOrWhiteSpace(atual) && !string.IsNullOrWhiteSpace(novo)) { usou = true; return novo; }
                return atual;
            }
            Titulo = Usa(Titulo, outro.Titulo);
            Autores = Usa(Autores, outro.Autores);
            Editora = Usa(Editora, outro.Editora);
            Descricao = Usa(Descricao, outro.Descricao);
            Categoria = Usa(Categoria, outro.Categoria);
            Idioma = Usa(Idioma, outro.Idioma);
            UrlCapa = Usa(UrlCapa, outro.UrlCapa);
            if (Paginas <= 0 && outro.Paginas > 0) { Paginas = outro.Paginas; usou = true; }
            if (!DataPublicacao.HasValue && outro.DataPublicacao.HasValue) { DataPublicacao = outro.DataPublicacao; usou = true; }
            if (usou) Fonte += " + " + outro.Fonte;
            return usou;
        }

        public bool Incompleto => string.IsNullOrWhiteSpace(Autores) || string.IsNullOrWhiteSpace(Editora)
                                  || string.IsNullOrWhiteSpace(UrlCapa) || Paginas <= 0;
    }

    /// <summary>
    /// Busca os dados de um livro pelo ISBN, sempre por consulta EXATA e conferindo o ISBN devolvido:
    ///   1. BrasilAPI (agrega CBL, Mercado Editorial etc. — melhor para livros nacionais)
    ///   2. Open Library (consulta exata por ISBN)
    ///   3. Google Books (é uma busca; só aceita o volume cujo ISBN bate com o pesquisado)
    /// A primeira fonte que encontrar o livro define os dados; as seguintes só completam campos vazios.
    /// Nenhuma das APIs precisa de chave.
    /// </summary>
    public static class IsbnService
    {
        static IsbnService()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }

        // ================== ISBN: normalização, validação e conversão ==================

        public static string Normalizar(string isbn) =>
            new string((isbn ?? "").Where(c => char.IsDigit(c) || c == 'X' || c == 'x').ToArray()).ToUpperInvariant();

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

        /// <summary>Converte para ISBN-13 (o ISBN-10 vira 978 + 9 dígitos + novo dígito verificador).</summary>
        public static string ParaIsbn13(string isbn)
        {
            isbn = Normalizar(isbn);
            if (isbn.Length == 13) return isbn;
            if (isbn.Length != 10) return isbn;
            string base12 = "978" + isbn.Substring(0, 9);
            int soma = 0;
            for (int i = 0; i < 12; i++) soma += (base12[i] - '0') * (i % 2 == 0 ? 1 : 3);
            return base12 + ((10 - soma % 10) % 10);
        }

        /// <summary>Converte para ISBN-10 quando possível (só ISBN-13 iniciados por 978). Senão retorna null.</summary>
        public static string ParaIsbn10(string isbn)
        {
            isbn = Normalizar(isbn);
            if (isbn.Length == 10) return isbn;
            if (isbn.Length != 13 || !isbn.StartsWith("978")) return null;
            string base9 = isbn.Substring(3, 9);
            int soma = 0;
            for (int i = 0; i < 9; i++) soma += (base9[i] - '0') * (10 - i);
            int dv = (11 - soma % 11) % 11;
            return base9 + (dv == 10 ? "X" : dv.ToString());
        }

        /// <summary>Dois ISBNs representam o mesmo livro (aceita um em 10 e outro em 13 dígitos).</summary>
        public static bool Mesmo(string a, string b)
        {
            a = Normalizar(a); b = Normalizar(b);
            if (a.Length == 0 || b.Length == 0) return false;
            return ParaIsbn13(a) == ParaIsbn13(b);
        }

        // ================== Busca ==================

        /// <summary>Retorna os dados ou null se nenhuma fonte encontrou este ISBN exato.</summary>
        public static DadosIsbn Buscar(string isbn)
        {
            isbn = Normalizar(isbn);
            if (!Valido(isbn)) throw new ApplicationException("ISBN inválido. Confira os 10 ou 13 dígitos.");

            var fontes = new List<Func<string, DadosIsbn>> { BuscarBrasilApi, BuscarOpenLibrary, BuscarGoogle };
            DadosIsbn resultado = null;
            var erros = new List<string>();

            foreach (var fonte in fontes)
            {
                if (resultado != null && !resultado.Incompleto) break;
                try
                {
                    var d = fonte(isbn);
                    if (d == null) continue;
                    if (resultado == null) resultado = d;
                    else resultado.Complementar(d);
                }
                catch (Exception ex)
                {
                    erros.Add(ex.Message);
                }
            }

            if (resultado == null && erros.Count == 3)
                throw new ApplicationException("Não foi possível consultar o ISBN (verifique a internet): " + erros[0]);
            if (resultado != null) resultado.Isbn = isbn;
            return resultado;
        }

        private static string Baixar(string url)
        {
            using (var wc = new WebClient { Encoding = Encoding.UTF8 })
            {
                wc.Headers[HttpRequestHeader.UserAgent] = "Biblion/2.1 (sistema de biblioteca)";
                return wc.DownloadString(url);
            }
        }

        private static bool NaoEncontrado(WebException ex) => (ex.Response as HttpWebResponse)?.StatusCode == HttpStatusCode.NotFound;

        private static DadosIsbn BuscarBrasilApi(string isbn)
        {
            try { return LerBrasilApi(Baixar("https://brasilapi.com.br/api/isbn/v1/" + ParaIsbn13(isbn)), isbn); }
            catch (WebException ex) when (NaoEncontrado(ex)) { return null; }
        }

        private static DadosIsbn BuscarOpenLibrary(string isbn)
        {
            string i13 = ParaIsbn13(isbn);
            return LerOpenLibrary(Baixar($"https://openlibrary.org/api/books?bibkeys=ISBN:{i13}&format=json&jscmd=data"), isbn);
        }

        private static DadosIsbn BuscarGoogle(string isbn)
        {
            return LerGoogle(Baixar("https://www.googleapis.com/books/v1/volumes?q=isbn:" + ParaIsbn13(isbn)), isbn);
        }

        // ================== Leitura das respostas (públicas para os testes) ==================

        public static DadosIsbn LerBrasilApi(string json, string isbnPesquisado)
        {
            var o = JObject.Parse(json);
            if (o["title"] == null) return null;
            // A BrasilAPI devolve o ISBN do registro encontrado: se não for o pesquisado, descarta
            string devolvido = (string)o["isbn"];
            if (!string.IsNullOrEmpty(devolvido) && !Mesmo(devolvido, isbnPesquisado)) return null;

            string provedor = (string)o["provider"];
            return new DadosIsbn
            {
                Fonte = "BrasilAPI" + (string.IsNullOrEmpty(provedor) ? "" : $" ({provedor})"),
                Titulo = Juntar((string)o["title"], (string)o["subtitle"]),
                Autores = Lista(o["authors"] as JArray),
                Editora = (string)o["publisher"],
                Descricao = (string)o["synopsis"],
                Categoria = Lista(o["subjects"] as JArray, 3),
                Idioma = (string)o["language"],
                UrlCapa = (string)o["cover_url"],
                Paginas = (int?)o["page_count"] ?? 0,
                DataPublicacao = Data((string)o["year"])
            };
        }

        public static DadosIsbn LerOpenLibrary(string json, string isbnPesquisado)
        {
            var o = JObject.Parse(json);
            var livro = o.Properties().FirstOrDefault()?.Value as JObject;
            if (livro == null || livro["title"] == null) return null;

            // Confere os identificadores devolvidos (quando vierem)
            var ids = livro["identifiers"];
            var isbns = ((ids?["isbn_13"] as JArray)?.Select(x => (string)x) ?? Enumerable.Empty<string>())
                .Concat((ids?["isbn_10"] as JArray)?.Select(x => (string)x) ?? Enumerable.Empty<string>()).ToList();
            if (isbns.Count > 0 && !isbns.Any(x => Mesmo(x, isbnPesquisado))) return null;

            return new DadosIsbn
            {
                Fonte = "Open Library",
                Titulo = Juntar((string)livro["title"], (string)livro["subtitle"]),
                Autores = Lista((livro["authors"] as JArray)?.Select(a => a["name"])),
                Editora = Lista((livro["publishers"] as JArray)?.Select(a => a["name"]), 1),
                Descricao = (string)livro["notes"] ?? ((livro["excerpts"] as JArray)?.FirstOrDefault()?["text"] as JValue)?.ToString(),
                Categoria = Lista((livro["subjects"] as JArray)?.Select(a => a["name"]), 3),
                UrlCapa = (string)livro["cover"]?["large"] ?? (string)livro["cover"]?["medium"],
                Paginas = (int?)livro["number_of_pages"] ?? 0,
                DataPublicacao = Data((string)livro["publish_date"])
            };
        }

        public static DadosIsbn LerGoogle(string json, string isbnPesquisado)
        {
            var o = JObject.Parse(json);
            var itens = o["items"] as JArray;
            if (itens == null) return null;

            // O Google Books faz uma BUSCA: só aceita o volume cujo ISBN confere com o pesquisado
            var v = itens.Select(i => i["volumeInfo"])
                .FirstOrDefault(info => (info?["industryIdentifiers"] as JArray)?
                    .Any(id => ((string)id["type"] ?? "").StartsWith("ISBN") && Mesmo((string)id["identifier"], isbnPesquisado)) == true);
            if (v == null) return null;

            return new DadosIsbn
            {
                Fonte = "Google Books",
                Titulo = Juntar((string)v["title"], (string)v["subtitle"]),
                Autores = Lista(v["authors"] as JArray),
                Editora = (string)v["publisher"],
                Descricao = (string)v["description"],
                Categoria = Lista(v["categories"] as JArray),
                Idioma = (string)v["language"],
                UrlCapa = ((string)v["imageLinks"]?["thumbnail"])?.Replace("http://", "https://"),
                Paginas = (int?)v["pageCount"] ?? 0,
                DataPublicacao = Data((string)v["publishedDate"])
            };
        }

        /// <summary>Baixa a capa para um arquivo temporário (a tela de livros copia para a pasta img ao gravar).</summary>
        public static string BaixarCapa(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            string ext = url.ToLowerInvariant().Contains(".png") ? ".png" : ".jpg";
            string destino = Path.Combine(Path.GetTempPath(), "biblion_capa_" + Guid.NewGuid().ToString("N") + ext);
            using (var wc = new WebClient())
            {
                wc.Headers[HttpRequestHeader.UserAgent] = "Biblion/2.1 (sistema de biblioteca)";
                wc.DownloadFile(url, destino);
            }
            // capas "vazias" (imagem de 1x1 que algumas APIs devolvem) são descartadas
            return new FileInfo(destino).Length > 1000 ? destino : null;
        }

        // ================== Auxiliares ==================

        private static string Lista(IEnumerable<JToken> itens, int maximo = int.MaxValue)
        {
            if (itens == null) return "";
            return string.Join(", ", itens.Select(x => x?.ToString()?.Trim()).Where(x => !string.IsNullOrEmpty(x)).Take(maximo));
        }

        private static string Juntar(string titulo, string subtitulo) =>
            string.IsNullOrWhiteSpace(subtitulo) ? titulo : $"{titulo}: {subtitulo}";

        private static DateTime? Data(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;
            texto = texto.Trim();
            string[] formatos = { "yyyy-MM-dd", "yyyy-MM", "yyyy", "MMMM d, yyyy", "MMM d, yyyy", "MMMM yyyy", "d MMMM yyyy" };
            if (DateTime.TryParseExact(texto, formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d)) return d;
            // Open Library às vezes traz só o ano no meio do texto (ex.: "c1999")
            var ano = System.Text.RegularExpressions.Regex.Match(texto, @"\b(1[5-9]\d\d|20\d\d)\b");
            return ano.Success ? new DateTime(int.Parse(ano.Value), 1, 1) : (DateTime?)null;
        }
    }
}
