using Biblion.DAL;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

/// <summary>Relatórios gerenciais. Cada relatório é uma consulta que recebe o período (de/até).</summary>
public class RelatorioController
{
    public class Relatorio
    {
        public string Codigo, Nome;
        public bool UsaPeriodo;
        public Func<DateTime, DateTime, DataTable> Gerar;
    }

    public static readonly List<Relatorio> Relatorios = new List<Relatorio>
    {
        new Relatorio { Codigo = "ATRASOS", Nome = "Empréstimos em atraso", Gerar = (de, ate) => Banco.Consultar(@"
            SELECT em.id AS Nº, c.nome AS Cliente, c.telefone AS Telefone, l.titulo AS Livro, ex.codigo AS Exemplar,
                   strftime('%d/%m/%Y', em.data_prevista) AS Previsto,
                   CAST(julianday(@h) - julianday(em.data_prevista) AS INTEGER) AS [Dias de atraso],
                   CAST(julianday(@h) - julianday(em.data_prevista) AS INTEGER) * @multa AS [Multa estimada]
            FROM tbemprestimos em
            LEFT JOIN tbcliente c ON c.id = em.cliente_id
            LEFT JOIN tbexemplares ex ON ex.id = em.exemplar_id
            LEFT JOIN tblivros l ON l.id = ex.livro_id
            WHERE em.status = 'A' AND em.data_prevista < @h
            ORDER BY em.data_prevista", "@h", DateTime.Today, "@multa", Configuracao.Decimal("multa_dia", 1m)) },

        new Relatorio { Codigo = "CLIENTES_PENDENTES", Nome = "Clientes com pendências (atrasos e multas)", Gerar = (de, ate) => Banco.Consultar(@"
            SELECT * FROM (
              SELECT c.id AS Id, c.nome AS Cliente, c.telefone AS Telefone, c.email AS [E-mail],
                     (SELECT COUNT(*) FROM tbemprestimos e WHERE e.cliente_id = c.id AND e.status = 'A' AND e.data_prevista < @h) AS [Livros atrasados],
                     (SELECT COALESCE(SUM(f.valor), 0) FROM tbfinanceiro f WHERE f.cliente_id = c.id AND f.tipo = 'R' AND f.status = 'A') AS [Valor em aberto]
              FROM tbcliente c) x
            WHERE x.[Livros atrasados] > 0 OR x.[Valor em aberto] > 0
            ORDER BY x.[Valor em aberto] DESC, x.Cliente", "@h", DateTime.Today) },

        new Relatorio { Codigo = "MAIS_EMPRESTADOS", Nome = "Livros mais emprestados", UsaPeriodo = true, Gerar = (de, ate) => Banco.Consultar(@"
            SELECT l.titulo AS Livro, l.autores AS Autores, COUNT(*) AS Empréstimos, COUNT(DISTINCT em.cliente_id) AS [Clientes diferentes]
            FROM tbemprestimos em
            JOIN tbexemplares ex ON ex.id = em.exemplar_id
            JOIN tblivros l ON l.id = ex.livro_id
            WHERE em.data_emprestimo BETWEEN @de AND @ate
            GROUP BY l.id ORDER BY Empréstimos DESC, l.titulo LIMIT 100", "@de", de, "@ate", ate) },

        new Relatorio { Codigo = "MAIS_VENDIDOS", Nome = "Livros mais vendidos", UsaPeriodo = true, Gerar = (de, ate) => Banco.Consultar(@"
            SELECT l.titulo AS Livro, l.editora AS Editora, SUM(i.quantidade) AS Quantidade, SUM(i.quantidade * i.valor_unitario) AS [Valor vendido]
            FROM tbvenda_itens i
            JOIN tbvendas v ON v.id = i.venda_id AND v.status = 'F'
            JOIN tblivros l ON l.id = i.livro_id
            WHERE v.data >= @de AND v.data < @ate1
            GROUP BY l.id ORDER BY Quantidade DESC, l.titulo LIMIT 100", "@de", de, "@ate1", ate.AddDays(1)) },

        new Relatorio { Codigo = "VENDAS_DIA", Nome = "Vendas por dia", UsaPeriodo = true, Gerar = (de, ate) => Banco.Consultar(@"
            SELECT strftime('%d/%m/%Y', v.data) AS Dia, COUNT(*) AS Vendas, SUM(v.subtotal) AS Subtotal, SUM(v.desconto) AS Desconto, SUM(v.total) AS Total
            FROM tbvendas v
            WHERE v.status = 'F' AND v.data >= @de AND v.data < @ate1
            GROUP BY date(v.data) ORDER BY date(v.data)", "@de", de, "@ate1", ate.AddDays(1)) },

        new Relatorio { Codigo = "VENDAS_PAGAMENTO", Nome = "Vendas por forma de pagamento", UsaPeriodo = true, Gerar = (de, ate) => Banco.Consultar(@"
            SELECT v.forma_pagamento AS [Forma de pagamento], COUNT(*) AS Vendas, SUM(v.total) AS Total
            FROM tbvendas v
            WHERE v.status = 'F' AND v.data >= @de AND v.data < @ate1
            GROUP BY v.forma_pagamento ORDER BY Total DESC", "@de", de, "@ate1", ate.AddDays(1)) },

        new Relatorio { Codigo = "ESTOQUE_BAIXO", Nome = "Estoque abaixo do mínimo", Gerar = (de, ate) => Banco.Consultar($@"
            SELECT * FROM (
              SELECT l.id AS Id, l.titulo AS Livro, l.editora AS Editora, l.estoque_minimo AS Mínimo, {EstoqueController.SqlSaldo} AS Saldo
              FROM tblivros l WHERE l.status = 'A') x
            WHERE x.Saldo < x.Mínimo ORDER BY (x.Mínimo - x.Saldo) DESC") },

        new Relatorio { Codigo = "POSICAO_ESTOQUE", Nome = "Posição do estoque (valorizado pelo preço de venda)", Gerar = (de, ate) => Banco.Consultar($@"
            SELECT * FROM (
              SELECT l.id AS Id, l.titulo AS Livro, l.preco AS [Preço], {EstoqueController.SqlSaldo} AS Saldo,
                     l.preco * {EstoqueController.SqlSaldo} AS [Valor em estoque]
              FROM tblivros l) x
            WHERE x.Saldo <> 0 ORDER BY x.Livro") },

        new Relatorio { Codigo = "CONSIG_VENCIDAS", Nome = "Consignações com acerto vencido", Gerar = (de, ate) => Banco.Consultar(@"
            SELECT co.id AS Nº, c.nome AS Cliente, c.telefone AS Telefone,
                   strftime('%d/%m/%Y', co.data_saida) AS Saída, strftime('%d/%m/%Y', co.data_prevista_acerto) AS [Acerto previsto],
                   CAST(julianday(@h) - julianday(co.data_prevista_acerto) AS INTEGER) AS [Dias vencido],
                   (SELECT SUM(i.quantidade - i.quantidade_vendida - i.quantidade_devolvida) FROM tbconsignacao_itens i WHERE i.consignacao_id = co.id) AS [Livros pendentes]
            FROM tbconsignacoes co LEFT JOIN tbcliente c ON c.id = co.cliente_id
            WHERE co.status = 'A' AND co.data_prevista_acerto < @h
            ORDER BY co.data_prevista_acerto", "@h", DateTime.Today) },

        new Relatorio { Codigo = "CONTAS_ABERTO", Nome = "Contas em aberto (a pagar e a receber)", UsaPeriodo = true, Gerar = (de, ate) => Banco.Consultar(@"
            SELECT f.id AS Id, CASE f.tipo WHEN 'P' THEN 'Pagar' ELSE 'Receber' END AS Tipo, f.descricao AS Descrição,
                   COALESCE(c.nome, fo.nome, '') AS [Cliente/Fornecedor], strftime('%d/%m/%Y', f.vencimento) AS Vencimento,
                   f.valor AS Valor, CASE WHEN f.vencimento < @h THEN 'VENCIDO' ELSE '' END AS Situação
            FROM tbfinanceiro f
            LEFT JOIN tbcliente c ON c.id = f.cliente_id
            LEFT JOIN tbfornecedores fo ON fo.id = f.fornecedor_id
            WHERE f.status = 'A' AND f.vencimento BETWEEN @de AND @ate
            ORDER BY f.vencimento", "@h", DateTime.Today, "@de", de, "@ate", ate) },

        new Relatorio { Codigo = "FLUXO_CAIXA", Nome = "Fluxo de caixa realizado (pagamentos e recebimentos)", UsaPeriodo = true, Gerar = (de, ate) => Banco.Consultar(@"
            SELECT strftime('%d/%m/%Y', d.dia) AS Dia, d.Entradas, d.Saídas, d.Entradas - d.Saídas AS Saldo FROM (
              SELECT date(x.data) AS dia, SUM(x.entrada) AS Entradas, SUM(x.saida) AS Saídas FROM (
                SELECT v.data, v.total AS entrada, 0 AS saida FROM tbvendas v
                  WHERE v.status = 'F' AND v.forma_pagamento <> 'A prazo' AND v.data >= @de AND v.data < @ate1
                UNION ALL
                SELECT f.data_pagamento, CASE f.tipo WHEN 'R' THEN f.valor ELSE 0 END, CASE f.tipo WHEN 'P' THEN f.valor ELSE 0 END
                  FROM tbfinanceiro f WHERE f.status = 'P' AND f.data_pagamento BETWEEN @de AND @ate
              ) x GROUP BY date(x.data)) d
            ORDER BY d.dia", "@de", de, "@ate", ate, "@ate1", ate.AddDays(1)) },

        new Relatorio { Codigo = "RESERVAS", Nome = "Reservas aguardando / disponíveis para retirada", Gerar = (de, ate) => Banco.Consultar(@"
            SELECT r.id AS Nº, l.titulo AS Livro, c.nome AS Cliente, c.telefone AS Telefone,
                   strftime('%d/%m/%Y', r.data_reserva) AS Reserva,
                   CASE r.status WHEN 'D' THEN 'DISPONÍVEL desde ' || strftime('%d/%m/%Y', r.data_disponivel) ELSE 'Aguardando' END AS Situação
            FROM tbreservas r LEFT JOIN tblivros l ON l.id = r.livro_id LEFT JOIN tbcliente c ON c.id = r.cliente_id
            WHERE r.status IN ('A', 'D')
            ORDER BY CASE r.status WHEN 'D' THEN 0 ELSE 1 END, l.titulo, r.data_reserva") },

        new Relatorio { Codigo = "AUDITORIA", Nome = "Log de auditoria (quem fez o quê)", UsaPeriodo = true, Gerar = (de, ate) => Banco.Consultar(@"
            SELECT a.id AS Id, strftime('%d/%m/%Y %H:%M:%S', a.data) AS Data, a.usuario AS Usuário, a.acao AS Ação,
                   a.tabela AS Tabela, a.registro_id AS Registro, a.detalhes AS Detalhes
            FROM tbauditoria a
            WHERE a.data >= @de AND a.data < @ate1
            ORDER BY a.id DESC LIMIT 5000", "@de", de, "@ate1", ate.AddDays(1)) },
    };

    public static Relatorio Obter(string codigo) => Relatorios.FirstOrDefault(r => r.Codigo == codigo);
}
