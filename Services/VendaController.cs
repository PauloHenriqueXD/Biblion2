using Biblion.DAL;
using Biblion.Entities;
using Biblion.Services;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

public class VendaItem
{
    public int LivroId { get; set; }
    public string Titulo { get; set; }
    public int Quantidade { get; set; }
    public decimal ValorUnitario { get; set; }
    public decimal Total => Math.Round(Quantidade * ValorUnitario, 2);
}

/// <summary>
/// Vendas (PDV). Ao finalizar: baixa o estoque e, se for "A prazo", gera a conta a receber.
/// Cancelar devolve o estoque e cancela a conta a receber em aberto.
/// Status: F = Finalizada | C = Cancelada
/// </summary>
public class VendaController
{
    public static readonly string[] FormasPagamento = { "Dinheiro", "Pix", "Cartão de débito", "Cartão de crédito", "A prazo" };

    public DataTable Listar(string termo, string status, DateTime? de = null, DateTime? ate = null)
    {
        string sql = @"
            SELECT v.id AS Id, strftime('%d/%m/%Y %H:%M', v.data) AS Data, COALESCE(c.nome, '(consumidor)') AS Cliente,
                   (SELECT SUM(i.quantidade) FROM tbvenda_itens i WHERE i.venda_id = v.id) AS Itens,
                   v.forma_pagamento AS Pagamento, v.subtotal AS Subtotal, v.desconto AS Desconto, v.total AS Total,
                   CASE v.status WHEN 'F' THEN 'Finalizada' ELSE 'Cancelada' END AS Status, v.usuario AS Usuário
            FROM tbvendas v LEFT JOIN tbcliente c ON c.id = v.cliente_id
            WHERE (COALESCE(c.nome, '') LIKE @t OR CAST(v.id AS TEXT) = @n)";
        if (status != "T") sql += " AND v.status = @s";
        if (de.HasValue) sql += " AND v.data >= @de";
        if (ate.HasValue) sql += " AND v.data < @ate";
        return Banco.Consultar(sql + " ORDER BY v.id DESC", "@t", $"%{termo}%", "@n", termo, "@s", status,
            "@de", de?.Date, "@ate", ate?.Date.AddDays(1));
    }

    public DataRow Obter(int id)
    {
        DataTable t = Banco.Consultar(@"SELECT v.*, c.nome AS cliente_nome FROM tbvendas v LEFT JOIN tbcliente c ON c.id = v.cliente_id
                                        WHERE v.id = @id", "@id", id);
        return t.Rows.Count > 0 ? t.Rows[0] : null;
    }

    public List<VendaItem> ObterItens(int vendaId)
    {
        return Banco.Consultar(@"SELECT i.livro_id, l.titulo, i.quantidade, i.valor_unitario FROM tbvenda_itens i
                                 LEFT JOIN tblivros l ON l.id = i.livro_id WHERE i.venda_id = @v ORDER BY i.id", "@v", vendaId)
            .AsEnumerable()
            .Select(r => new VendaItem
            {
                LivroId = Banco.LerInt(r["livro_id"]),
                Titulo = Banco.LerTexto(r["titulo"]),
                Quantidade = Banco.LerInt(r["quantidade"]),
                ValorUnitario = Banco.LerDecimal(r["valor_unitario"])
            }).ToList();
    }

    public DataTable ListarLivrosParaVenda() => Banco.Consultar(
        $"SELECT l.id, l.titulo || ' (estoque: ' || {EstoqueController.SqlSaldo} || ')' AS descricao, l.preco FROM tblivros l ORDER BY l.titulo");

    public int Finalizar(int? clienteId, string formaPagamento, decimal desconto, IList<VendaItem> itens, DateTime vencimento, string observacao)
    {
        if (itens == null || itens.Count == 0) throw new ApplicationException("Adicione pelo menos um item à venda.");
        if (itens.Any(i => i.Quantidade <= 0)) throw new ApplicationException("Todos os itens devem ter quantidade maior que zero.");
        if (itens.Any(i => i.ValorUnitario < 0)) throw new ApplicationException("Valor unitário inválido.");
        if (string.IsNullOrWhiteSpace(formaPagamento)) throw new ApplicationException("Selecione a forma de pagamento.");
        if (formaPagamento == "A prazo" && (clienteId ?? 0) <= 0) throw new ApplicationException("Venda a prazo exige um cliente.");

        decimal subtotal = itens.Sum(i => i.Total);
        if (desconto < 0 || desconto > subtotal) throw new ApplicationException("O desconto não pode ser negativo nem maior que o subtotal.");
        decimal total = subtotal - desconto;

        int id = 0;
        Banco.Transacao(t =>
        {
            // confere estoque somando itens repetidos do mesmo livro
            foreach (var g in itens.GroupBy(i => i.LivroId))
                EstoqueController.ConferirSaldo(t, g.Key, g.Sum(i => i.Quantidade), g.First().Titulo);

            id = Banco.ProximoId("tbvendas", t);
            t.Executar(@"INSERT INTO tbvendas (guid, id, cliente_id, data, forma_pagamento, subtotal, desconto, total, status, observacao, usuario)
                         VALUES (@g, @id, @c, @d, @fp, @sub, @desc, @tot, 'F', @o, @u)",
                "@g", Guid.NewGuid().ToString(), "@id", id, "@c", clienteId > 0 ? clienteId : null,
                "@d", DateTime.Now.ToString(Banco.FormatoDataHora), "@fp", formaPagamento,
                "@sub", subtotal, "@desc", desconto, "@tot", total, "@o", observacao, "@u", Globais.usuarioLogin);

            int itemId = Banco.ProximoId("tbvenda_itens", t);
            foreach (var i in itens)
            {
                t.Executar(@"INSERT INTO tbvenda_itens (guid, id, venda_id, livro_id, quantidade, valor_unitario) VALUES (@g, @id, @v, @l, @q, @vu)",
                    "@g", Guid.NewGuid().ToString(), "@id", itemId++, "@v", id, "@l", i.LivroId, "@q", i.Quantidade, "@vu", i.ValorUnitario);
                EstoqueController.Movimentar(t, i.LivroId, "S", i.Quantidade, "VENDA", id, null, i.ValorUnitario);
            }

            if (formaPagamento == "A prazo" && total > 0)
                FinanceiroController.Lancar(t, "R", $"Venda nº {id} (a prazo)", clienteId, null, total, vencimento, "VENDA", id);
        });

        Auditoria.Registrar("VENDA", "tbvendas", id, $"{formaPagamento} {total:N2}");
        return id;
    }

    public void Cancelar(int id, string motivo)
    {
        DataRow v = Obter(id);
        if (v == null) throw new ApplicationException("Venda não encontrada.");
        if (Banco.LerTexto(v["status"]) != "F") throw new ApplicationException("Esta venda já está cancelada.");

        int recebidas = Convert.ToInt32(Banco.Escalar("SELECT COUNT(*) FROM tbfinanceiro WHERE origem = 'VENDA' AND referencia = @r AND status = 'P'", "@r", id));
        if (recebidas > 0) throw new ApplicationException("A conta a receber desta venda já foi recebida. Estorne o recebimento no Financeiro antes de cancelar.");

        Banco.Transacao(t =>
        {
            foreach (var i in ObterItens(id))
                EstoqueController.Movimentar(t, i.LivroId, "E", i.Quantidade, "VENDA_CANCELADA", id, null, i.ValorUnitario);
            t.Executar("UPDATE tbfinanceiro SET status = 'C' WHERE origem = 'VENDA' AND referencia = @r AND status = 'A'", "@r", id);
            t.Executar("UPDATE tbvendas SET status = 'C', observacao = TRIM(COALESCE(observacao, '') || ' | Cancelada: ' || @m) WHERE id = @id",
                "@id", id, "@m", motivo ?? "");
        });
        Auditoria.Registrar("CANCELAR", "tbvendas", id, motivo);
    }
}
