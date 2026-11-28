using Biblion.DAL;
using Biblion.Services;
using System;
using System.Data;

/// <summary>Cadastro de fornecedores e editoras.</summary>
public class FornecedorController
{
    public DataTable Listar(string termo, string status)
    {
        string sql = @"SELECT id AS Id, nome AS Nome, documento AS Documento, telefone AS Telefone, email AS Email, contato AS Contato,
                       CASE status WHEN 'A' THEN 'Ativo' ELSE 'Inativo' END AS Status
                       FROM tbfornecedores
                       WHERE (nome LIKE @t OR documento LIKE @t OR contato LIKE @t)";
        if (status != "T") sql += " AND status = @s";
        return Banco.Consultar(sql + " ORDER BY nome", "@t", $"%{termo}%", "@s", status);
    }

    public DataRow Obter(int id)
    {
        DataTable t = Banco.Consultar("SELECT * FROM tbfornecedores WHERE id = @id", "@id", id);
        return t.Rows.Count > 0 ? t.Rows[0] : null;
    }

    /// <summary>Fornecedores ativos para preencher combos.</summary>
    public DataTable ListarAtivos() => Banco.Consultar("SELECT id, nome FROM tbfornecedores WHERE status = 'A' ORDER BY nome");

    public int Gravar(int id, string nome, string documento, string email, string telefone, string contato, string cidade, string observacao, string status)
    {
        if (string.IsNullOrWhiteSpace(nome)) throw new ApplicationException("Informe o nome do fornecedor.");

        if (id == 0)
        {
            id = Banco.ProximoId("tbfornecedores");
            Banco.Executar(@"INSERT INTO tbfornecedores (guid, id, nome, documento, email, telefone, contato, cidade, observacao, status)
                             VALUES (@g, @id, @n, @d, @e, @t, @c, @ci, @o, @s)",
                "@g", Guid.NewGuid().ToString(), "@id", id, "@n", nome.Trim(), "@d", documento, "@e", email, "@t", telefone,
                "@c", contato, "@ci", cidade, "@o", observacao, "@s", status);
            Auditoria.Registrar("INCLUIR", "tbfornecedores", id, nome);
        }
        else
        {
            Banco.Executar(@"UPDATE tbfornecedores SET nome = @n, documento = @d, email = @e, telefone = @t, contato = @c, cidade = @ci,
                             observacao = @o, status = @s WHERE id = @id",
                "@id", id, "@n", nome.Trim(), "@d", documento, "@e", email, "@t", telefone, "@c", contato, "@ci", cidade, "@o", observacao, "@s", status);
            Auditoria.Registrar("ALTERAR", "tbfornecedores", id, nome);
        }
        return id;
    }

    public bool Excluir(int id)
    {
        int usos = Convert.ToInt32(Banco.Escalar(
            "SELECT (SELECT COUNT(*) FROM tbestoque_movimentos WHERE fornecedor_id = @id) + (SELECT COUNT(*) FROM tbfinanceiro WHERE fornecedor_id = @id)", "@id", id));
        if (usos > 0)
            throw new ApplicationException("Este fornecedor possui movimentações de estoque ou contas vinculadas. Inative-o em vez de excluir.");

        bool ok = Banco.Executar("DELETE FROM tbfornecedores WHERE id = @id", "@id", id) > 0;
        if (ok) Auditoria.Registrar("EXCLUIR", "tbfornecedores", id);
        return ok;
    }
}
