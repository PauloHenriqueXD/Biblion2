using Biblion.DAL;
using Biblion.Services;
using System;
using System.Data;

/// <summary>
/// Exemplares: cada cópia física de um livro, com código próprio e situação.
/// Situação: D = Disponível | E = Emprestado | M = Manutenção/danificado | B = Baixado (descartado/perdido)
/// </summary>
public class ExemplarController
{
    public const string SqlSituacao = "CASE e.situacao WHEN 'D' THEN 'Disponível' WHEN 'E' THEN 'Emprestado' WHEN 'M' THEN 'Manutenção' WHEN 'B' THEN 'Baixado' ELSE e.situacao END";

    public DataTable Listar(string termo, string situacao)
    {
        string sql = $@"SELECT e.id AS Id, e.codigo AS Código, l.titulo AS Livro, l.isbn AS ISBN, {SqlSituacao} AS Situação,
                        strftime('%d/%m/%Y', e.data_aquisicao) AS Aquisição
                        FROM tbexemplares e
                        LEFT JOIN tblivros l ON l.id = e.livro_id
                        WHERE (e.codigo LIKE @t OR l.titulo LIKE @t OR l.isbn LIKE @t)";
        if (situacao != "T") sql += " AND e.situacao = @s";
        return Banco.Consultar(sql + " ORDER BY l.titulo, e.codigo", "@t", $"%{termo}%", "@s", situacao);
    }

    public DataRow Obter(int id)
    {
        DataTable t = Banco.Consultar("SELECT * FROM tbexemplares WHERE id = @id", "@id", id);
        return t.Rows.Count > 0 ? t.Rows[0] : null;
    }

    /// <summary>Exemplares disponíveis para empréstimo (texto: código - título).</summary>
    public DataTable ListarDisponiveis()
    {
        return Banco.Consultar(@"SELECT e.id, e.codigo || ' - ' || l.titulo AS descricao
                                 FROM tbexemplares e JOIN tblivros l ON l.id = e.livro_id
                                 WHERE e.situacao = 'D' ORDER BY l.titulo, e.codigo");
    }

    public string SugerirCodigo(int livroId)
    {
        int n = Convert.ToInt32(Banco.Escalar("SELECT COUNT(*) FROM tbexemplares WHERE livro_id = @l", "@l", livroId)) + 1;
        string codigo;
        do
        {
            codigo = $"LIV{livroId:0000}-{n:000}";
            n++;
        } while (Convert.ToInt32(Banco.Escalar("SELECT COUNT(*) FROM tbexemplares WHERE codigo = @c", "@c", codigo)) > 0);
        return codigo;
    }

    public int Gravar(int id, int livroId, string codigo, string situacao, DateTime dataAquisicao, string observacao)
    {
        if (livroId <= 0) throw new ApplicationException("Selecione o livro.");
        if (string.IsNullOrWhiteSpace(codigo)) throw new ApplicationException("Informe o código do exemplar.");
        if (situacao == "E") throw new ApplicationException("A situação \"Emprestado\" é definida automaticamente pelo módulo de empréstimos.");

        int repetido = Convert.ToInt32(Banco.Escalar("SELECT COUNT(*) FROM tbexemplares WHERE codigo = @c AND id <> @id", "@c", codigo.Trim(), "@id", id));
        if (repetido > 0) throw new ApplicationException("Já existe um exemplar com este código.");

        if (id == 0)
        {
            id = Banco.ProximoId("tbexemplares");
            Banco.Executar(@"INSERT INTO tbexemplares (guid, id, livro_id, codigo, situacao, data_aquisicao, observacao)
                             VALUES (@g, @id, @l, @c, @s, @d, @o)",
                "@g", Guid.NewGuid().ToString(), "@id", id, "@l", livroId, "@c", codigo.Trim(), "@s", situacao, "@d", dataAquisicao.Date, "@o", observacao);
            Auditoria.Registrar("INCLUIR", "tbexemplares", id, codigo);
        }
        else
        {
            Banco.Executar("UPDATE tbexemplares SET livro_id = @l, codigo = @c, situacao = @s, data_aquisicao = @d, observacao = @o WHERE id = @id",
                "@id", id, "@l", livroId, "@c", codigo.Trim(), "@s", situacao, "@d", dataAquisicao.Date, "@o", observacao);
            Auditoria.Registrar("ALTERAR", "tbexemplares", id, codigo);
        }
        return id;
    }

    /// <summary>Cria vários exemplares de uma vez para o mesmo livro.</summary>
    public int GerarExemplares(int livroId, int quantidade)
    {
        int ultimo = 0;
        for (int i = 0; i < quantidade; i++)
        {
            ultimo = Gravar(0, livroId, SugerirCodigo(livroId), "D", DateTime.Today, "Gerado automaticamente");
        }
        return ultimo;
    }

    public bool Excluir(int id)
    {
        int emprestimos = Convert.ToInt32(Banco.Escalar("SELECT COUNT(*) FROM tbemprestimos WHERE exemplar_id = @id", "@id", id));
        if (emprestimos > 0)
            throw new ApplicationException("Este exemplar já teve empréstimos e não pode ser excluído. Altere a situação para \"Baixado\".");

        bool ok = Banco.Executar("DELETE FROM tbexemplares WHERE id = @id", "@id", id) > 0;
        if (ok) Auditoria.Registrar("EXCLUIR", "tbexemplares", id);
        return ok;
    }
}
