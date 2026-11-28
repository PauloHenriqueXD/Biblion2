using Biblion.DAL;
using Biblion.Entities;
using Biblion.Services;
using System;
using System.Data;

/// <summary>
/// Estoque de livros para venda/consignação. O saldo é sempre calculado pelos movimentos
/// (entradas - saídas), assim todo o histórico fica registrado.
/// Tipo: E = Entrada | S = Saída
/// Origem: COMPRA, AJUSTE, VENDA, VENDA_CANCELADA, CONSIGNACAO, DEVOLUCAO...
/// </summary>
public class EstoqueController
{
    public const string SqlSaldo = "COALESCE((SELECT SUM(CASE m.tipo WHEN 'E' THEN m.quantidade ELSE -m.quantidade END) FROM tbestoque_movimentos m WHERE m.livro_id = l.id), 0)";

    /// <summary>filtro: T = todos | B = abaixo do mínimo | Z = zerados/negativos | P = com estoque</summary>
    public DataTable ListarLivros(string termo, string filtro)
    {
        string sql = $@"SELECT * FROM (
                          SELECT l.id AS Id, l.titulo AS Título, l.isbn AS ISBN, l.editora AS Editora,
                                 l.preco AS [Preço], l.estoque_minimo AS Mínimo, {SqlSaldo} AS Saldo
                          FROM tblivros l
                          WHERE (l.titulo LIKE @t OR l.isbn LIKE @t OR l.editora LIKE @t)) x";
        if (filtro == "B") sql += " WHERE x.Saldo < x.Mínimo";
        else if (filtro == "Z") sql += " WHERE x.Saldo <= 0";
        else if (filtro == "P") sql += " WHERE x.Saldo > 0";
        return Banco.Consultar(sql + " ORDER BY x.Título", "@t", $"%{termo}%");
    }

    public DataTable ListarMovimentos(int livroId)
    {
        return Banco.Consultar(@"
            SELECT m.id AS Id, strftime('%d/%m/%Y %H:%M', m.data) AS Data,
                   CASE m.tipo WHEN 'E' THEN 'Entrada' ELSE 'Saída' END AS Tipo,
                   m.quantidade AS Qtd, m.origem AS Origem, m.referencia AS Ref,
                   f.nome AS Fornecedor, m.valor_unitario AS [Valor unit.], m.observacao AS Observação, m.usuario AS Usuário
            FROM tbestoque_movimentos m
            LEFT JOIN tbfornecedores f ON f.id = m.fornecedor_id
            WHERE m.livro_id = @l ORDER BY m.data DESC, m.id DESC", "@l", livroId);
    }

    internal static int Saldo(int livroId, Transacao t = null)
    {
        const string sql = "SELECT COALESCE(SUM(CASE tipo WHEN 'E' THEN quantidade ELSE -quantidade END), 0) FROM tbestoque_movimentos WHERE livro_id = @l";
        object v = t != null ? t.Escalar(sql, "@l", livroId) : Banco.Escalar(sql, "@l", livroId);
        return Convert.ToInt32(v);
    }

    /// <summary>Grava um movimento. Use dentro de uma transação quando fizer parte de uma venda/consignação.</summary>
    internal static int Movimentar(Transacao t, int livroId, string tipo, int quantidade, string origem, int? referencia,
                                 int? fornecedorId = null, decimal valorUnitario = 0, string observacao = null)
    {
        if (quantidade <= 0) throw new ApplicationException("A quantidade deve ser maior que zero.");
        int id = Banco.ProximoId("tbestoque_movimentos", t);
        t.Executar(@"INSERT INTO tbestoque_movimentos (guid, id, livro_id, data, tipo, quantidade, origem, referencia, fornecedor_id, valor_unitario, observacao, usuario)
                     VALUES (@g, @id, @l, @d, @tp, @q, @o, @r, @f, @v, @obs, @u)",
            "@g", Guid.NewGuid().ToString(), "@id", id, "@l", livroId, "@d", DateTime.Now.ToString(Banco.FormatoDataHora),
            "@tp", tipo, "@q", quantidade, "@o", origem, "@r", referencia, "@f", fornecedorId,
            "@v", valorUnitario, "@obs", observacao, "@u", Globais.usuarioLogin);
        return id;
    }

    /// <summary>Confere se há saldo para a saída (respeitando a configuração de estoque negativo).</summary>
    internal static void ConferirSaldo(Transacao t, int livroId, int quantidade, string titulo)
    {
        if (Configuracao.Booleano("permitir_estoque_negativo")) return;
        int saldo = Saldo(livroId, t);
        if (saldo < quantidade)
            throw new ApplicationException($"Estoque insuficiente para \"{titulo}\": saldo {saldo}, solicitado {quantidade}.\n" +
                                           "(Para permitir, habilite o estoque negativo nas Configurações.)");
    }

    /// <summary>
    /// Entrada manual (compra). Se "gerarContaPagar" e houver valor, lança a conta a pagar para o fornecedor.
    /// </summary>
    public void Entrada(int livroId, int quantidade, int? fornecedorId, decimal valorUnitario, string observacao, bool gerarContaPagar, DateTime vencimento)
    {
        if (livroId <= 0) throw new ApplicationException("Selecione o livro.");
        int movId = 0;
        Banco.Transacao(t =>
        {
            movId = Movimentar(t, livroId, "E", quantidade, "COMPRA", null, fornecedorId, valorUnitario, observacao);
            decimal total = valorUnitario * quantidade;
            if (gerarContaPagar && total > 0)
            {
                string titulo = Banco.LerTexto(t.Escalar("SELECT titulo FROM tblivros WHERE id = @id", "@id", livroId));
                FinanceiroController.Lancar(t, "P", $"Compra de {quantidade}x {titulo}", null, fornecedorId, total, vencimento, "COMPRA", movId);
            }
        });
        Auditoria.Registrar("ENTRADA", "tbestoque_movimentos", movId, $"Livro {livroId}, qtd {quantidade}");
    }

    public void Saida(int livroId, int quantidade, string motivo, string observacao)
    {
        if (livroId <= 0) throw new ApplicationException("Selecione o livro.");
        int movId = 0;
        Banco.Transacao(t =>
        {
            ConferirSaldo(t, livroId, quantidade, Banco.LerTexto(t.Escalar("SELECT titulo FROM tblivros WHERE id = @id", "@id", livroId)));
            movId = Movimentar(t, livroId, "S", quantidade, string.IsNullOrWhiteSpace(motivo) ? "SAIDA" : motivo, null, null, 0, observacao);
        });
        Auditoria.Registrar("SAIDA", "tbestoque_movimentos", movId, $"Livro {livroId}, qtd {quantidade}");
    }

    /// <summary>Ajusta o saldo para a quantidade contada (inventário).</summary>
    public int Ajustar(int livroId, int saldoContado, string observacao)
    {
        int diferenca = saldoContado - Saldo(livroId);
        if (diferenca == 0) return 0;
        int movId = 0;
        Banco.Transacao(t =>
        {
            movId = Movimentar(t, livroId, diferenca > 0 ? "E" : "S", Math.Abs(diferenca), "AJUSTE", null, null, 0,
                               string.IsNullOrWhiteSpace(observacao) ? "Ajuste de inventário" : observacao);
        });
        Auditoria.Registrar("AJUSTE", "tbestoque_movimentos", movId, $"Livro {livroId}, diferença {diferenca}");
        return diferenca;
    }

    public void DefinirPrecoEMinimo(int livroId, decimal preco, int minimo)
    {
        Banco.Executar("UPDATE tblivros SET preco = @p, estoque_minimo = @m WHERE id = @id", "@id", livroId, "@p", preco, "@m", minimo);
        Auditoria.Registrar("ALTERAR", "tblivros", livroId, $"Preço {preco:N2}, mínimo {minimo}");
    }

    /// <summary>Exclui um movimento manual (compra/ajuste/saída avulsa). Movimentos de venda/consignação são controlados pelos próprios módulos.</summary>
    public void ExcluirMovimento(int movimentoId)
    {
        DataTable m = Banco.Consultar("SELECT origem FROM tbestoque_movimentos WHERE id = @id", "@id", movimentoId);
        if (m.Rows.Count == 0) return;
        string origem = Banco.LerTexto(m.Rows[0]["origem"]);
        if (origem.StartsWith("VENDA") || origem == "CONSIGNACAO")
            throw new ApplicationException("Este movimento foi gerado por uma venda/consignação. Cancele ou altere o documento de origem.");

        int pagas = Convert.ToInt32(Banco.Escalar("SELECT COUNT(*) FROM tbfinanceiro WHERE origem = 'COMPRA' AND referencia = @r AND status = 'P'", "@r", movimentoId));
        if (pagas > 0) throw new ApplicationException("A conta a pagar desta compra já foi paga. Estorne o pagamento antes.");

        Banco.Transacao(t =>
        {
            t.Executar("DELETE FROM tbfinanceiro WHERE origem = 'COMPRA' AND referencia = @r", "@r", movimentoId);
            t.Executar("DELETE FROM tbestoque_movimentos WHERE id = @id", "@id", movimentoId);
        });
        Auditoria.Registrar("EXCLUIR", "tbestoque_movimentos", movimentoId);
    }
}
