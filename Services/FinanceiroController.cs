using Biblion.DAL;
using Biblion.Services;
using System;
using System.Data;

/// <summary>
/// Contas a pagar (P) e a receber (R).
/// Status: A = Em aberto | P = Pago/Recebido | C = Cancelado
/// Origem: MANUAL, MULTA, VENDA, CONSIGNACAO, COMPRA
/// </summary>
public class FinanceiroController
{
    /// <summary>tipo: P, R ou T (todos). status: A, P, C, V (vencidas) ou T.</summary>
    public DataTable Listar(string termo, string tipo, string status, DateTime? de = null, DateTime? ate = null)
    {
        string hoje = DateTime.Today.ToString(Banco.FormatoData);
        string sql = $@"
            SELECT f.id AS Id, CASE f.tipo WHEN 'P' THEN 'Pagar' ELSE 'Receber' END AS Tipo,
                   f.descricao AS Descrição, COALESCE(c.nome, fo.nome, '') AS [Cliente/Fornecedor],
                   f.valor AS Valor, strftime('%d/%m/%Y', f.vencimento) AS Vencimento,
                   strftime('%d/%m/%Y', f.data_pagamento) AS Pagamento, f.origem AS Origem,
                   CASE f.status WHEN 'P' THEN (CASE f.tipo WHEN 'P' THEN 'Pago' ELSE 'Recebido' END)
                                 WHEN 'C' THEN 'Cancelado'
                                 WHEN 'A' THEN (CASE WHEN f.vencimento < '{hoje}' THEN 'VENCIDO' ELSE 'Em aberto' END) END AS Status
            FROM tbfinanceiro f
            LEFT JOIN tbcliente c ON c.id = f.cliente_id
            LEFT JOIN tbfornecedores fo ON fo.id = f.fornecedor_id
            WHERE (f.descricao LIKE @t OR c.nome LIKE @t OR fo.nome LIKE @t)";
        if (tipo == "P" || tipo == "R") sql += " AND f.tipo = @tipo";
        if (status == "V") sql += $" AND f.status = 'A' AND f.vencimento < '{hoje}'";
        else if (status != "T") sql += " AND f.status = @s";
        if (de.HasValue) sql += " AND f.vencimento >= @de";
        if (ate.HasValue) sql += " AND f.vencimento <= @ate";
        return Banco.Consultar(sql + " ORDER BY f.status, f.vencimento, f.id",
            "@t", $"%{termo}%", "@tipo", tipo, "@s", status, "@de", de?.Date, "@ate", ate?.Date);
    }

    public DataRow Obter(int id)
    {
        DataTable t = Banco.Consultar("SELECT * FROM tbfinanceiro WHERE id = @id", "@id", id);
        return t.Rows.Count > 0 ? t.Rows[0] : null;
    }

    /// <summary>Totais em aberto: [0] a receber, [1] a pagar, [2] vencidos a receber, [3] vencidos a pagar.</summary>
    public decimal[] Totais()
    {
        DataTable t = Banco.Consultar(@"SELECT
            COALESCE(SUM(CASE WHEN tipo = 'R' THEN valor END), 0),
            COALESCE(SUM(CASE WHEN tipo = 'P' THEN valor END), 0),
            COALESCE(SUM(CASE WHEN tipo = 'R' AND vencimento < @h THEN valor END), 0),
            COALESCE(SUM(CASE WHEN tipo = 'P' AND vencimento < @h THEN valor END), 0)
            FROM tbfinanceiro WHERE status = 'A'", "@h", DateTime.Today);
        var r = t.Rows[0];
        return new[] { Banco.LerDecimal(r[0]), Banco.LerDecimal(r[1]), Banco.LerDecimal(r[2]), Banco.LerDecimal(r[3]) };
    }

    /// <summary>Lança uma conta dentro de uma transação já aberta (usado por vendas, compras, multas e consignações).</summary>
    internal static int Lancar(Transacao t, string tipo, string descricao, int? clienteId, int? fornecedorId, decimal valor,
                             DateTime vencimento, string origem, int? referencia, string observacao = null)
    {
        int id = Banco.ProximoId("tbfinanceiro", t);
        t.Executar(@"INSERT INTO tbfinanceiro (guid, id, tipo, descricao, cliente_id, fornecedor_id, valor, vencimento, status, origem, referencia, observacao)
                     VALUES (@g, @id, @tp, @d, @c, @f, @v, @venc, 'A', @o, @r, @obs)",
            "@g", Guid.NewGuid().ToString(), "@id", id, "@tp", tipo, "@d", descricao, "@c", clienteId, "@f", fornecedorId,
            "@v", Math.Round(valor, 2), "@venc", vencimento.Date, "@o", origem, "@r", referencia, "@obs", observacao);
        return id;
    }

    public int Gravar(int id, string tipo, string descricao, int? clienteId, int? fornecedorId, decimal valor, DateTime vencimento, string observacao)
    {
        if (tipo != "P" && tipo != "R") throw new ApplicationException("Informe se é conta a pagar ou a receber.");
        if (string.IsNullOrWhiteSpace(descricao)) throw new ApplicationException("Informe a descrição.");
        if (valor <= 0) throw new ApplicationException("O valor deve ser maior que zero.");

        if (id == 0)
        {
            Banco.Transacao(t => id = Lancar(t, tipo, descricao.Trim(), clienteId, fornecedorId, valor, vencimento, "MANUAL", null, observacao));
            Auditoria.Registrar("INCLUIR", "tbfinanceiro", id, $"{tipo} {valor:N2}");
        }
        else
        {
            DataRow r = Obter(id);
            if (r == null) throw new ApplicationException("Lançamento não encontrado.");
            if (Banco.LerTexto(r["status"]) != "A") throw new ApplicationException("Somente lançamentos em aberto podem ser alterados.");
            Banco.Executar(@"UPDATE tbfinanceiro SET tipo = @tp, descricao = @d, cliente_id = @c, fornecedor_id = @f, valor = @v,
                             vencimento = @venc, observacao = @obs WHERE id = @id",
                "@id", id, "@tp", tipo, "@d", descricao.Trim(), "@c", clienteId, "@f", fornecedorId, "@v", Math.Round(valor, 2),
                "@venc", vencimento.Date, "@obs", observacao);
            Auditoria.Registrar("ALTERAR", "tbfinanceiro", id, $"{tipo} {valor:N2}");
        }
        return id;
    }

    public void Baixar(int id, DateTime dataPagamento)
    {
        DataRow r = Obter(id);
        if (r == null) throw new ApplicationException("Lançamento não encontrado.");
        if (Banco.LerTexto(r["status"]) != "A") throw new ApplicationException("Este lançamento não está em aberto.");
        Banco.Executar("UPDATE tbfinanceiro SET status = 'P', data_pagamento = @d WHERE id = @id", "@id", id, "@d", dataPagamento.Date);
        Auditoria.Registrar("BAIXAR", "tbfinanceiro", id, dataPagamento.ToString("dd/MM/yyyy"));
    }

    public void Estornar(int id)
    {
        DataRow r = Obter(id);
        if (r == null) throw new ApplicationException("Lançamento não encontrado.");
        if (Banco.LerTexto(r["status"]) != "P") throw new ApplicationException("Somente lançamentos pagos/recebidos podem ser estornados.");
        Banco.Executar("UPDATE tbfinanceiro SET status = 'A', data_pagamento = NULL WHERE id = @id", "@id", id);
        Auditoria.Registrar("ESTORNAR", "tbfinanceiro", id);
    }

    public void Cancelar(int id)
    {
        DataRow r = Obter(id);
        if (r == null) throw new ApplicationException("Lançamento não encontrado.");
        if (Banco.LerTexto(r["status"]) != "A") throw new ApplicationException("Somente lançamentos em aberto podem ser cancelados.");
        Banco.Executar("UPDATE tbfinanceiro SET status = 'C' WHERE id = @id", "@id", id);
        Auditoria.Registrar("CANCELAR", "tbfinanceiro", id);
    }

    public bool Excluir(int id)
    {
        DataRow r = Obter(id);
        if (r == null) return false;
        if (Banco.LerTexto(r["origem"]) != "MANUAL")
            throw new ApplicationException("Este lançamento foi gerado automaticamente (" + Banco.LerTexto(r["origem"]) + "). Use \"Cancelar\" em vez de excluir.");
        bool ok = Banco.Executar("DELETE FROM tbfinanceiro WHERE id = @id", "@id", id) > 0;
        if (ok) Auditoria.Registrar("EXCLUIR", "tbfinanceiro", id);
        return ok;
    }
}
