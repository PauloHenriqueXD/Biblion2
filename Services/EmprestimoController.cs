using Biblion.DAL;
using Biblion.Entities;
using Biblion.Services;
using System;
using System.Data;

/// <summary>
/// Empréstimos de exemplares, renovações, devoluções e multas por atraso.
/// Status do empréstimo: A = Aberto | D = Devolvido
/// </summary>
public class EmprestimoController
{
    /// <summary>filtro: A = abertos | T = atrasados | D = devolvidos | * = todos</summary>
    public DataTable Listar(string termo, string filtro)
    {
        string hoje = DateTime.Today.ToString(Banco.FormatoData);
        string sql = $@"
            SELECT em.id AS Id, c.nome AS Cliente, l.titulo AS Livro, ex.codigo AS Exemplar,
                   strftime('%d/%m/%Y', em.data_emprestimo) AS Empréstimo,
                   strftime('%d/%m/%Y', em.data_prevista) AS Previsto,
                   strftime('%d/%m/%Y', em.data_devolucao) AS Devolução,
                   CASE WHEN em.status = 'A' AND em.data_prevista < '{hoje}'
                        THEN CAST(julianday('{hoje}') - julianday(em.data_prevista) AS INTEGER) ELSE 0 END AS Atraso,
                   em.renovacoes AS Renov,
                   em.multa AS Multa,
                   CASE WHEN em.status = 'D' THEN 'Devolvido'
                        WHEN em.data_prevista < '{hoje}' THEN 'ATRASADO'
                        ELSE 'Aberto' END AS Situação
            FROM tbemprestimos em
            LEFT JOIN tbcliente c ON c.id = em.cliente_id
            LEFT JOIN tbexemplares ex ON ex.id = em.exemplar_id
            LEFT JOIN tblivros l ON l.id = ex.livro_id
            WHERE (c.nome LIKE @t OR l.titulo LIKE @t OR ex.codigo LIKE @t)";

        if (filtro == "A") sql += " AND em.status = 'A'";
        else if (filtro == "T") sql += $" AND em.status = 'A' AND em.data_prevista < '{hoje}'";
        else if (filtro == "D") sql += " AND em.status = 'D'";

        return Banco.Consultar(sql + " ORDER BY em.status, em.data_prevista, em.id DESC", "@t", $"%{termo}%");
    }

    public DataRow Obter(int id)
    {
        DataTable t = Banco.Consultar(@"SELECT em.*, ex.livro_id FROM tbemprestimos em
                                        LEFT JOIN tbexemplares ex ON ex.id = em.exemplar_id WHERE em.id = @id", "@id", id);
        return t.Rows.Count > 0 ? t.Rows[0] : null;
    }

    public DataTable ListarClientesAtivos() => Banco.Consultar("SELECT id, nome FROM tbcliente WHERE status = 'A' ORDER BY nome");

    public DataTable ListarTodosExemplares() => Banco.Consultar(
        "SELECT e.id, e.codigo || ' - ' || l.titulo AS descricao FROM tbexemplares e JOIN tblivros l ON l.id = e.livro_id ORDER BY l.titulo, e.codigo");

    public static DateTime DataPrevista(DateTime dataEmprestimo) => dataEmprestimo.Date.AddDays(Configuracao.Inteiro("prazo_emprestimo_dias", 14));

    /// <summary>
    /// Se o livro deste exemplar tem fila de reserva e o primeiro da fila é outro cliente, devolve um aviso.
    /// </summary>
    public string AvisoReserva(int clienteId, int exemplarId)
    {
        DataTable fila = Banco.Consultar(@"
            SELECT r.cliente_id, c.nome FROM tbreservas r
            JOIN tbexemplares e ON e.livro_id = r.livro_id
            LEFT JOIN tbcliente c ON c.id = r.cliente_id
            WHERE e.id = @ex AND r.status IN ('A', 'D')
            ORDER BY CASE r.status WHEN 'D' THEN 0 ELSE 1 END, r.data_reserva, r.id LIMIT 1", "@ex", exemplarId);

        if (fila.Rows.Count == 0) return null;
        if (Banco.LerInt(fila.Rows[0]["cliente_id"]) == clienteId) return null;
        return $"Este livro está reservado e o primeiro da fila é {Banco.LerTexto(fila.Rows[0]["nome"])}.";
    }

    public int Emprestar(int clienteId, int exemplarId, DateTime dataEmprestimo, DateTime dataPrevista, string observacao)
    {
        if (clienteId <= 0) throw new ApplicationException("Selecione o cliente.");
        if (exemplarId <= 0) throw new ApplicationException("Selecione o exemplar.");
        if (dataPrevista.Date < dataEmprestimo.Date) throw new ApplicationException("A data prevista de devolução não pode ser anterior à data do empréstimo.");

        string situacao = Banco.LerTexto(Banco.Escalar("SELECT situacao FROM tbexemplares WHERE id = @id", "@id", exemplarId));
        if (situacao != "D") throw new ApplicationException("Este exemplar não está disponível para empréstimo.");

        string statusCliente = Banco.LerTexto(Banco.Escalar("SELECT status FROM tbcliente WHERE id = @id", "@id", clienteId));
        if (statusCliente != "A") throw new ApplicationException("Somente clientes ativos podem pegar livros emprestados.");

        int abertos = Convert.ToInt32(Banco.Escalar("SELECT COUNT(*) FROM tbemprestimos WHERE cliente_id = @c AND status = 'A'", "@c", clienteId));
        int maximo = Configuracao.Inteiro("max_emprestimos_cliente", 3);
        if (abertos >= maximo) throw new ApplicationException($"O cliente já possui {abertos} empréstimo(s) em aberto (máximo permitido: {maximo}).");

        if (Configuracao.Booleano("bloquear_cliente_atraso"))
        {
            string pendencia = PendenciaCliente(clienteId);
            if (pendencia != null) throw new ApplicationException(pendencia + "\nRegularize antes de um novo empréstimo (ou desative o bloqueio nas Configurações).");
        }

        int id = 0;
        Banco.Transacao(t =>
        {
            id = Banco.ProximoId("tbemprestimos", t);
            t.Executar(@"INSERT INTO tbemprestimos (guid, id, exemplar_id, cliente_id, data_emprestimo, data_prevista, renovacoes, multa, status, observacao, usuario)
                         VALUES (@g, @id, @ex, @c, @de, @dp, 0, 0, 'A', @o, @u)",
                "@g", Guid.NewGuid().ToString(), "@id", id, "@ex", exemplarId, "@c", clienteId,
                "@de", dataEmprestimo.Date, "@dp", dataPrevista.Date, "@o", observacao, "@u", Globais.usuarioLogin);
            t.Executar("UPDATE tbexemplares SET situacao = 'E' WHERE id = @id", "@id", exemplarId);

            // Se o cliente tinha reserva deste livro, ela é concluída
            t.Executar(@"UPDATE tbreservas SET status = 'C'
                         WHERE cliente_id = @c AND status IN ('A', 'D') AND livro_id = (SELECT livro_id FROM tbexemplares WHERE id = @ex)",
                "@c", clienteId, "@ex", exemplarId);
        });

        Auditoria.Registrar("EMPRESTAR", "tbemprestimos", id, $"Exemplar {exemplarId} para cliente {clienteId}");
        return id;
    }

    /// <summary>Retorna a descrição da pendência do cliente (atraso ou multa em aberto), ou null.</summary>
    public string PendenciaCliente(int clienteId)
    {
        int atrasados = Convert.ToInt32(Banco.Escalar(
            "SELECT COUNT(*) FROM tbemprestimos WHERE cliente_id = @c AND status = 'A' AND data_prevista < @h",
            "@c", clienteId, "@h", DateTime.Today));
        if (atrasados > 0) return $"O cliente possui {atrasados} empréstimo(s) em atraso.";

        decimal multas = Banco.LerDecimal(Banco.Escalar(
            "SELECT COALESCE(SUM(valor), 0) FROM tbfinanceiro WHERE cliente_id = @c AND tipo = 'R' AND origem = 'MULTA' AND status = 'A'", "@c", clienteId));
        if (multas > 0) return $"O cliente possui {Apresentacao_Moeda(multas)} em multas não pagas.";

        return null;
    }

    public static int DiasAtraso(DateTime prevista, DateTime devolucao) => Math.Max(0, (devolucao.Date - prevista.Date).Days);

    public static decimal CalcularMulta(DateTime prevista, DateTime devolucao) =>
        DiasAtraso(prevista, devolucao) * Configuracao.Decimal("multa_dia", 1m);

    /// <summary>
    /// Registra a devolução. Gera a multa (conta a receber) se houver atraso e avisa o próximo da fila de reservas.
    /// Retorna uma mensagem com o resumo para mostrar ao usuário.
    /// </summary>
    public string Devolver(int id, DateTime dataDevolucao, bool exemplarDanificado)
    {
        DataRow em = Obter(id);
        if (em == null) throw new ApplicationException("Empréstimo não encontrado.");
        if (Banco.LerTexto(em["status"]) != "A") throw new ApplicationException("Este empréstimo já foi devolvido.");

        DateTime prevista = Banco.LerData(em["data_prevista"]).Value;
        DateTime emprestimo = Banco.LerData(em["data_emprestimo"]).Value;
        if (dataDevolucao.Date < emprestimo.Date) throw new ApplicationException("A data de devolução não pode ser anterior à data do empréstimo.");

        int dias = DiasAtraso(prevista, dataDevolucao);
        decimal multa = CalcularMulta(prevista, dataDevolucao);
        int exemplarId = Banco.LerInt(em["exemplar_id"]);
        int livroId = Banco.LerInt(em["livro_id"]);
        int clienteId = Banco.LerInt(em["cliente_id"]);
        string avisoReserva = "";

        Banco.Transacao(t =>
        {
            t.Executar("UPDATE tbemprestimos SET status = 'D', data_devolucao = @d, multa = @m WHERE id = @id",
                "@id", id, "@d", dataDevolucao.Date, "@m", multa);
            t.Executar("UPDATE tbexemplares SET situacao = @s WHERE id = @id", "@id", exemplarId, "@s", exemplarDanificado ? "M" : "D");

            if (multa > 0)
            {
                t.Executar(@"INSERT INTO tbfinanceiro (guid, id, tipo, descricao, cliente_id, valor, vencimento, status, origem, referencia)
                             VALUES (@g, @id, 'R', @desc, @c, @v, @venc, 'A', 'MULTA', @ref)",
                    "@g", Guid.NewGuid().ToString(), "@id", Banco.ProximoId("tbfinanceiro", t),
                    "@desc", $"Multa por atraso - empréstimo nº {id} ({dias} dia(s))", "@c", clienteId, "@v", multa,
                    "@venc", DateTime.Today, "@ref", id);
            }

            // Fila de reservas: o primeiro que está aguardando passa a "Disponível para retirada"
            if (!exemplarDanificado)
            {
                DataTable proximo = t.Consultar(@"SELECT r.id, c.nome, c.telefone FROM tbreservas r LEFT JOIN tbcliente c ON c.id = r.cliente_id
                                                  WHERE r.livro_id = @l AND r.status = 'A' ORDER BY r.data_reserva, r.id LIMIT 1", "@l", livroId);
                if (proximo.Rows.Count > 0)
                {
                    t.Executar("UPDATE tbreservas SET status = 'D', data_disponivel = @d WHERE id = @id",
                        "@id", Banco.LerInt(proximo.Rows[0]["id"]), "@d", DateTime.Today);
                    avisoReserva = $"\n\nATENÇÃO: este livro estava reservado. Avise {Banco.LerTexto(proximo.Rows[0]["nome"])} " +
                                   $"(tel.: {Banco.LerTexto(proximo.Rows[0]["telefone"])}) que ele está disponível para retirada.";
                }
            }
        });

        Auditoria.Registrar("DEVOLVER", "tbemprestimos", id, multa > 0 ? $"Multa de {multa:N2}" : "Sem atraso");

        string msg = "Devolução registrada!";
        if (multa > 0) msg += $"\n\nAtraso de {dias} dia(s). Multa de {Apresentacao_Moeda(multa)} lançada em Contas a Receber.";
        return msg + avisoReserva;
    }

    public DateTime Renovar(int id)
    {
        DataRow em = Obter(id);
        if (em == null) throw new ApplicationException("Empréstimo não encontrado.");
        if (Banco.LerTexto(em["status"]) != "A") throw new ApplicationException("Só é possível renovar empréstimos em aberto.");

        DateTime prevista = Banco.LerData(em["data_prevista"]).Value;
        if (prevista < DateTime.Today) throw new ApplicationException("Empréstimo em atraso não pode ser renovado. Registre a devolução.");

        int renovacoes = Banco.LerInt(em["renovacoes"]);
        int maximo = Configuracao.Inteiro("max_renovacoes", 2);
        if (renovacoes >= maximo) throw new ApplicationException($"Limite de renovações atingido ({maximo}).");

        int reservas = Convert.ToInt32(Banco.Escalar("SELECT COUNT(*) FROM tbreservas WHERE livro_id = @l AND status = 'A' AND cliente_id <> @c",
            "@l", Banco.LerInt(em["livro_id"]), "@c", Banco.LerInt(em["cliente_id"])));
        if (reservas > 0) throw new ApplicationException("Não é possível renovar: há outros clientes na fila de reserva deste livro.");

        DateTime nova = DataPrevista(prevista > DateTime.Today ? prevista : DateTime.Today);
        Banco.Executar("UPDATE tbemprestimos SET data_prevista = @d, renovacoes = renovacoes + 1 WHERE id = @id", "@id", id, "@d", nova);
        Auditoria.Registrar("RENOVAR", "tbemprestimos", id, "Nova data: " + nova.ToString("dd/MM/yyyy"));
        return nova;
    }

    /// <summary>Exclui um empréstimo lançado por engano. Se estava aberto, o exemplar volta a ficar disponível.</summary>
    public bool Excluir(int id)
    {
        DataRow em = Obter(id);
        if (em == null) return false;
        int multas = Convert.ToInt32(Banco.Escalar(
            "SELECT COUNT(*) FROM tbfinanceiro WHERE origem = 'MULTA' AND referencia = @r AND status = 'P'", "@r", id));
        if (multas > 0) throw new ApplicationException("Este empréstimo tem multa já paga e não pode ser excluído.");

        Banco.Transacao(t =>
        {
            if (Banco.LerTexto(em["status"]) == "A")
                t.Executar("UPDATE tbexemplares SET situacao = 'D' WHERE id = @id AND situacao = 'E'", "@id", Banco.LerInt(em["exemplar_id"]));
            t.Executar("DELETE FROM tbfinanceiro WHERE origem = 'MULTA' AND referencia = @r", "@r", id);
            t.Executar("DELETE FROM tbemprestimos WHERE id = @id", "@id", id);
        });
        Auditoria.Registrar("EXCLUIR", "tbemprestimos", id);
        return true;
    }

    private static string Apresentacao_Moeda(decimal v) => v.ToString("C", new System.Globalization.CultureInfo("pt-BR"));
}

/// <summary>
/// Reservas de livros (fila de espera).
/// Status: A = Aguardando | D = Disponível para retirada | C = Concluída (emprestado) | X = Cancelada
/// </summary>
public class ReservaController
{
    public DataTable Listar(string termo, string status)
    {
        string sql = @"
            SELECT r.id AS Id, c.nome AS Cliente, c.telefone AS Telefone, l.titulo AS Livro,
                   strftime('%d/%m/%Y', r.data_reserva) AS Reserva,
                   CASE WHEN r.status = 'A' THEN
                        (SELECT COUNT(*) FROM tbreservas r2 WHERE r2.livro_id = r.livro_id AND r2.status = 'A'
                          AND (r2.data_reserva < r.data_reserva OR (r2.data_reserva = r.data_reserva AND r2.id < r.id))) + 1
                   END AS Fila,
                   (SELECT COUNT(*) FROM tbexemplares e WHERE e.livro_id = r.livro_id AND e.situacao = 'D') AS [Exemplares disp.],
                   CASE r.status WHEN 'A' THEN 'Aguardando' WHEN 'D' THEN 'DISPONÍVEL p/ retirada' WHEN 'C' THEN 'Concluída' WHEN 'X' THEN 'Cancelada' END AS Status
            FROM tbreservas r
            LEFT JOIN tbcliente c ON c.id = r.cliente_id
            LEFT JOIN tblivros l ON l.id = r.livro_id
            WHERE (c.nome LIKE @t OR l.titulo LIKE @t)";
        if (status == "AD") sql += " AND r.status IN ('A', 'D')";
        else if (status != "T") sql += " AND r.status = @s";
        return Banco.Consultar(sql + " ORDER BY CASE r.status WHEN 'D' THEN 0 WHEN 'A' THEN 1 ELSE 2 END, r.data_reserva, r.id",
            "@t", $"%{termo}%", "@s", status);
    }

    public DataRow Obter(int id)
    {
        DataTable t = Banco.Consultar("SELECT * FROM tbreservas WHERE id = @id", "@id", id);
        return t.Rows.Count > 0 ? t.Rows[0] : null;
    }

    public int Gravar(int id, int clienteId, int livroId, DateTime data, string status, string observacao)
    {
        if (clienteId <= 0) throw new ApplicationException("Selecione o cliente.");
        if (livroId <= 0) throw new ApplicationException("Selecione o livro.");

        if (status == "A" || status == "D")
        {
            int duplicada = Convert.ToInt32(Banco.Escalar(
                "SELECT COUNT(*) FROM tbreservas WHERE cliente_id = @c AND livro_id = @l AND status IN ('A', 'D') AND id <> @id",
                "@c", clienteId, "@l", livroId, "@id", id));
            if (duplicada > 0) throw new ApplicationException("Este cliente já possui uma reserva ativa para este livro.");
        }

        if (id == 0)
        {
            id = Banco.ProximoId("tbreservas");
            Banco.Executar(@"INSERT INTO tbreservas (guid, id, livro_id, cliente_id, data_reserva, status, observacao)
                             VALUES (@g, @id, @l, @c, @d, @s, @o)",
                "@g", Guid.NewGuid().ToString(), "@id", id, "@l", livroId, "@c", clienteId, "@d", data.Date, "@s", status, "@o", observacao);
            Auditoria.Registrar("INCLUIR", "tbreservas", id);
        }
        else
        {
            Banco.Executar("UPDATE tbreservas SET livro_id = @l, cliente_id = @c, data_reserva = @d, status = @s, observacao = @o WHERE id = @id",
                "@id", id, "@l", livroId, "@c", clienteId, "@d", data.Date, "@s", status, "@o", observacao);
            Auditoria.Registrar("ALTERAR", "tbreservas", id, "Status " + status);
        }
        return id;
    }

    public bool Excluir(int id)
    {
        bool ok = Banco.Executar("DELETE FROM tbreservas WHERE id = @id", "@id", id) > 0;
        if (ok) Auditoria.Registrar("EXCLUIR", "tbreservas", id);
        return ok;
    }
}
