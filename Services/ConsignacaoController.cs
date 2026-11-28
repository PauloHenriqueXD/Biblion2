using Biblion.DAL;
using Biblion.Entities;
using Biblion.Services;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

public class ConsignacaoController
{
    // Datas são gravadas como texto no formato ISO (yyyy-MM-dd), que não depende da configuração regional do Windows
    private const string FormatoData = "yyyy-MM-dd";

    private static bool tabelasVerificadas = false;

    public ConsignacaoController()
    {
        GarantirTabelas();
    }

    /// <summary>
    /// Cria as tabelas de consignação caso ainda não existam no banco.
    /// Assim o sistema funciona mesmo com um banco antigo, sem precisar rodar scripts manualmente.
    /// </summary>
    public static void GarantirTabelas()
    {
        if (tabelasVerificadas) return;

        try
        {
            using (var conexao = new Conexao())
            {
                string sql = @"
                CREATE TABLE IF NOT EXISTS tbconsignacoes (
                    guid VARCHAR(37) PRIMARY KEY NOT NULL,
                    id INTEGER NOT NULL UNIQUE,
                    cliente_id INTEGER NOT NULL,
                    data_saida VARCHAR(10) NOT NULL,
                    data_prevista_acerto VARCHAR(10) NOT NULL,
                    data_acerto VARCHAR(10),
                    comissao REAL NOT NULL DEFAULT 0,
                    observacao TEXT,
                    status VARCHAR(1) NOT NULL DEFAULT 'A'
                );
                CREATE TABLE IF NOT EXISTS tbconsignacao_itens (
                    guid VARCHAR(37) PRIMARY KEY NOT NULL,
                    id INTEGER NOT NULL UNIQUE,
                    consignacao_id INTEGER NOT NULL REFERENCES tbconsignacoes (id),
                    livro_id INTEGER NOT NULL REFERENCES tblivros (id),
                    quantidade INTEGER NOT NULL,
                    quantidade_vendida INTEGER NOT NULL DEFAULT 0,
                    quantidade_devolvida INTEGER NOT NULL DEFAULT 0,
                    valor_unitario REAL NOT NULL DEFAULT 0
                );
                CREATE INDEX IF NOT EXISTS idx_consignacao_itens_consignacao ON tbconsignacao_itens (consignacao_id);";

                using (var comando = conexao.CriarComando(sql))
                {
                    comando.ExecuteNonQuery();
                }
            }
            tabelasVerificadas = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Erro ao criar as tabelas de consignação: " + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Lista as consignações já com os totais (livros, pendentes e valor vendido) para exibir na grid.
    /// </summary>
    public DataTable ListarParaGrid(string termo, string status)
    {
        DataTable table = new DataTable();
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Cliente", typeof(string));
        table.Columns.Add("Saída", typeof(DateTime));
        table.Columns.Add("Prev. Acerto", typeof(DateTime));
        table.Columns.Add("Livros", typeof(int));
        table.Columns.Add("Pendentes", typeof(int));
        table.Columns.Add("Vendido (R$)", typeof(decimal));
        table.Columns.Add("Status", typeof(string));

        try
        {
            string query = @"
                SELECT c.id, cl.nome AS cliente, c.data_saida, c.data_prevista_acerto, c.status,
                       COALESCE(SUM(i.quantidade), 0) AS livros,
                       COALESCE(SUM(i.quantidade - i.quantidade_vendida - i.quantidade_devolvida), 0) AS pendentes,
                       COALESCE(SUM(i.quantidade_vendida * i.valor_unitario), 0) AS vendido
                FROM tbconsignacoes c
                LEFT JOIN tbcliente cl ON cl.id = c.cliente_id
                LEFT JOIN tbconsignacao_itens i ON i.consignacao_id = c.id
                WHERE (COALESCE(cl.nome, '') LIKE @Termo OR CAST(c.id AS TEXT) LIKE @Termo)";

            // Filtro de status, exceto quando for "Todos" (T)
            if (status != "T")
            {
                query += " AND c.status = @Status";
            }
            query += " GROUP BY c.id ORDER BY c.id DESC";

            using (var conexao = new Conexao())
            using (var command = conexao.CriarComando(query))
            {
                command.Parameters.AddWithValue("@Termo", $"%{termo}%");
                if (status != "T")
                {
                    command.Parameters.AddWithValue("@Status", status);
                }

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        table.Rows.Add(
                            Convert.ToInt32(reader["id"]),
                            reader["cliente"].ToString(),
                            LerData(reader["data_saida"]) ?? (object)DBNull.Value,
                            LerData(reader["data_prevista_acerto"]) ?? (object)DBNull.Value,
                            Convert.ToInt32(reader["livros"]),
                            Convert.ToInt32(reader["pendentes"]),
                            Convert.ToDecimal(reader["vendido"]),
                            DescricaoStatus(reader["status"].ToString()));
                    }
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Erro ao listar consignações: " + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        return table;
    }

    public Consignacoes ObterConsignacaoPorId(int id)
    {
        Consignacoes consignacao = null;

        try
        {
            using (var conexao = new Conexao())
            {
                string query = @"
                    SELECT c.id, c.cliente_id, cl.nome AS cliente, c.data_saida, c.data_prevista_acerto, c.data_acerto,
                           c.comissao, c.observacao, c.status
                    FROM tbconsignacoes c
                    LEFT JOIN tbcliente cl ON cl.id = c.cliente_id
                    WHERE c.id = @id";

                using (var cmd = conexao.CriarComando(query))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            consignacao = new Consignacoes
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                ClienteId = Convert.ToInt32(reader["cliente_id"]),
                                ClienteNome = reader["cliente"].ToString(),
                                DataSaida = LerData(reader["data_saida"]) ?? DateTime.Today,
                                DataPrevistaAcerto = LerData(reader["data_prevista_acerto"]) ?? DateTime.Today,
                                DataAcerto = LerData(reader["data_acerto"]),
                                Comissao = Convert.ToDecimal(reader["comissao"]),
                                Observacao = reader["observacao"].ToString(),
                                Status = reader["status"].ToString()
                            };
                        }
                    }
                }

                if (consignacao == null) return null;

                string queryItens = @"
                    SELECT i.id, i.consignacao_id, i.livro_id, l.titulo, i.quantidade, i.quantidade_vendida,
                           i.quantidade_devolvida, i.valor_unitario
                    FROM tbconsignacao_itens i
                    LEFT JOIN tblivros l ON l.id = i.livro_id
                    WHERE i.consignacao_id = @id
                    ORDER BY i.id";

                using (var cmd = conexao.CriarComando(queryItens))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            consignacao.Itens.Add(new ConsignacaoItens
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                ConsignacaoId = Convert.ToInt32(reader["consignacao_id"]),
                                LivroId = Convert.ToInt32(reader["livro_id"]),
                                LivroTitulo = reader["titulo"].ToString(),
                                Quantidade = Convert.ToInt32(reader["quantidade"]),
                                QuantidadeVendida = Convert.ToInt32(reader["quantidade_vendida"]),
                                QuantidadeDevolvida = Convert.ToInt32(reader["quantidade_devolvida"]),
                                ValorUnitario = Convert.ToDecimal(reader["valor_unitario"])
                            });
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erro ao obter dados da consignação: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        return consignacao;
    }

    /// <summary>
    /// Valida as regras de negócio. Retorna a mensagem de erro, ou string vazia se estiver tudo certo.
    /// </summary>
    public string Validar(Consignacoes c)
    {
        if (c.ClienteId <= 0)
            return "Selecione o cliente da consignação.";
        if (c.Itens.Count == 0)
            return "Adicione ao menos um livro à consignação.";
        if (c.DataPrevistaAcerto.Date < c.DataSaida.Date)
            return "A data prevista de acerto não pode ser anterior à data de saída.";
        if (c.Comissao < 0 || c.Comissao > 100)
            return "A comissão deve estar entre 0% e 100%.";

        foreach (var item in c.Itens)
        {
            if (item.Quantidade <= 0)
                return $"A quantidade do livro \"{item.LivroTitulo}\" deve ser maior que zero.";
            if (item.QuantidadeVendida < 0 || item.QuantidadeDevolvida < 0)
                return $"As quantidades vendida/devolvida do livro \"{item.LivroTitulo}\" não podem ser negativas.";
            if (item.Pendente < 0)
                return $"No livro \"{item.LivroTitulo}\", vendidos + devolvidos ({item.QuantidadeVendida + item.QuantidadeDevolvida}) passam da quantidade enviada ({item.Quantidade}).";
            if (item.ValorUnitario < 0)
                return $"O valor do livro \"{item.LivroTitulo}\" não pode ser negativo.";
        }

        if (c.Status == "F" && c.TotalPendentes > 0)
            return $"Ainda há {c.TotalPendentes} livro(s) pendente(s). Informe-os como vendidos ou devolvidos antes de finalizar o acerto.";

        return "";
    }

    /// <summary>
    /// Grava a consignação (inclusão ou alteração) com todos os seus itens em uma única transação:
    /// ou grava tudo, ou não grava nada.
    /// </summary>
    public bool Salvar(Consignacoes c, bool inclusao)
    {
        string erro = Validar(c);
        if (erro != "")
        {
            MessageBox.Show(erro, "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        // Data do acerto é preenchida automaticamente ao finalizar
        if (c.Status == "F" && !c.DataAcerto.HasValue) c.DataAcerto = DateTime.Today;
        if (c.Status != "F") c.DataAcerto = null;

        if (!inclusao && AcertoRecebido(c.Id))
        {
            MessageBox.Show("O acerto desta consignação já foi recebido no Financeiro. Estorne o recebimento antes de alterá-la.",
                "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        try
        {
            if (inclusao)
            {
                c.Id = Globais.gerarNovoID("tbconsignacoes");
            }

            using (var conexao = new Conexao())
            {
                SQLiteConnection con = conexao.Conectar();
                using (SQLiteTransaction tx = con.BeginTransaction())
                {
                    string sqlCabecalho = inclusao
                        ? @"INSERT INTO tbconsignacoes (guid, id, cliente_id, data_saida, data_prevista_acerto, data_acerto, comissao, observacao, status)
                            VALUES (@guid, @id, @cliente_id, @data_saida, @data_prevista_acerto, @data_acerto, @comissao, @observacao, @status)"
                        : @"UPDATE tbconsignacoes SET cliente_id = @cliente_id, data_saida = @data_saida, data_prevista_acerto = @data_prevista_acerto,
                            data_acerto = @data_acerto, comissao = @comissao, observacao = @observacao, status = @status WHERE id = @id";

                    using (var cmd = new SQLiteCommand(sqlCabecalho, con, tx))
                    {
                        if (inclusao) cmd.Parameters.AddWithValue("@guid", Guid.NewGuid().ToString());
                        cmd.Parameters.AddWithValue("@id", c.Id);
                        cmd.Parameters.AddWithValue("@cliente_id", c.ClienteId);
                        cmd.Parameters.AddWithValue("@data_saida", c.DataSaida.ToString(FormatoData));
                        cmd.Parameters.AddWithValue("@data_prevista_acerto", c.DataPrevistaAcerto.ToString(FormatoData));
                        cmd.Parameters.AddWithValue("@data_acerto", c.DataAcerto.HasValue ? (object)c.DataAcerto.Value.ToString(FormatoData) : DBNull.Value);
                        cmd.Parameters.AddWithValue("@comissao", (double)c.Comissao);
                        cmd.Parameters.AddWithValue("@observacao", c.Observacao ?? "");
                        cmd.Parameters.AddWithValue("@status", c.Status);
                        cmd.ExecuteNonQuery();
                    }

                    // Itens: remove os antigos e grava a lista atual (mais simples e seguro do que comparar item a item)
                    using (var cmd = new SQLiteCommand("DELETE FROM tbconsignacao_itens WHERE consignacao_id = @id", con, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", c.Id);
                        cmd.ExecuteNonQuery();
                    }

                    int proximoIdItem;
                    using (var cmd = new SQLiteCommand("SELECT COALESCE(MAX(id), 0) + 1 FROM tbconsignacao_itens", con, tx))
                    {
                        proximoIdItem = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    string sqlItem = @"INSERT INTO tbconsignacao_itens
                        (guid, id, consignacao_id, livro_id, quantidade, quantidade_vendida, quantidade_devolvida, valor_unitario)
                        VALUES (@guid, @id, @consignacao_id, @livro_id, @quantidade, @quantidade_vendida, @quantidade_devolvida, @valor_unitario)";

                    foreach (var item in c.Itens)
                    {
                        using (var cmd = new SQLiteCommand(sqlItem, con, tx))
                        {
                            item.Id = proximoIdItem++;
                            item.ConsignacaoId = c.Id;
                            cmd.Parameters.AddWithValue("@guid", Guid.NewGuid().ToString());
                            cmd.Parameters.AddWithValue("@id", item.Id);
                            cmd.Parameters.AddWithValue("@consignacao_id", c.Id);
                            cmd.Parameters.AddWithValue("@livro_id", item.LivroId);
                            cmd.Parameters.AddWithValue("@quantidade", item.Quantidade);
                            cmd.Parameters.AddWithValue("@quantidade_vendida", item.QuantidadeVendida);
                            cmd.Parameters.AddWithValue("@quantidade_devolvida", item.QuantidadeDevolvida);
                            cmd.Parameters.AddWithValue("@valor_unitario", (double)item.ValorUnitario);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    SincronizarEstoqueEFinanceiro(new Transacao(con, tx), c);
                    tx.Commit();
                }
            }
            Auditoria.Registrar(inclusao ? "INCLUIR" : "ALTERAR", "tbconsignacoes", c.Id, "Status " + c.Status);
            return true;
        }
        catch (ApplicationException ex)
        {
            MessageBox.Show(ex.Message, "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erro ao gravar a consignação: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    public bool ExcluirConsignacao(int id)
    {
        if (id <= 0)
            throw new ArgumentException("Consignação inválida para exclusão.");

        if (AcertoRecebido(id))
        {
            MessageBox.Show("O acerto desta consignação já foi recebido no Financeiro. Estorne o recebimento antes de excluí-la.",
                "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        try
        {
            using (var conexao = new Conexao())
            {
                SQLiteConnection con = conexao.Conectar();
                using (SQLiteTransaction tx = con.BeginTransaction())
                {
                    var t = new Transacao(con, tx);
                    t.Executar("DELETE FROM tbestoque_movimentos WHERE origem = 'CONSIGNACAO' AND referencia = @id", "@id", id);
                    t.Executar("DELETE FROM tbfinanceiro WHERE origem = 'CONSIGNACAO' AND referencia = @id", "@id", id);

                    using (var cmd = new SQLiteCommand("DELETE FROM tbconsignacao_itens WHERE consignacao_id = @id", con, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }

                    int linhasAfetadas;
                    using (var cmd = new SQLiteCommand("DELETE FROM tbconsignacoes WHERE id = @id", con, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        linhasAfetadas = cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    if (linhasAfetadas > 0) Auditoria.Registrar("EXCLUIR", "tbconsignacoes", id);
                    return linhasAfetadas > 0;
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erro ao excluir consignação: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private static bool AcertoRecebido(int consignacaoId) =>
        Convert.ToInt32(Banco.Escalar("SELECT COUNT(*) FROM tbfinanceiro WHERE origem = 'CONSIGNACAO' AND referencia = @r AND status = 'P'",
            "@r", consignacaoId)) > 0;

    /// <summary>
    /// Refaz os movimentos de estoque e a conta a receber desta consignação (dentro da mesma transação da gravação):
    ///  - saída dos livros enviados e entrada dos devolvidos (cancelada = nenhum movimento, os livros voltaram);
    ///  - ao finalizar o acerto, lança a conta a receber com o valor líquido (vendido - comissão).
    /// </summary>
    private static void SincronizarEstoqueEFinanceiro(Transacao t, Consignacoes c)
    {
        t.Executar("DELETE FROM tbestoque_movimentos WHERE origem = 'CONSIGNACAO' AND referencia = @id", "@id", c.Id);
        t.Executar("DELETE FROM tbfinanceiro WHERE origem = 'CONSIGNACAO' AND referencia = @id AND status <> 'P'", "@id", c.Id);

        if (c.Status != "C")
        {
            foreach (var g in c.Itens.GroupBy(i => i.LivroId))
            {
                int liquido = g.Sum(i => i.Quantidade - i.QuantidadeDevolvida);
                if (liquido > 0) EstoqueController.ConferirSaldo(t, g.Key, liquido, g.First().LivroTitulo);
            }
            foreach (var item in c.Itens)
            {
                EstoqueController.Movimentar(t, item.LivroId, "S", item.Quantidade, "CONSIGNACAO", c.Id, null, item.ValorUnitario, "Enviado em consignação");
                if (item.QuantidadeDevolvida > 0)
                    EstoqueController.Movimentar(t, item.LivroId, "E", item.QuantidadeDevolvida, "CONSIGNACAO", c.Id, null, item.ValorUnitario, "Devolvido da consignação");
            }
        }

        if (c.Status == "F" && c.ValorReceber > 0)
        {
            FinanceiroController.Lancar(t, "R", $"Acerto da consignação nº {c.Id}", c.ClienteId, null, c.ValorReceber,
                c.DataAcerto ?? DateTime.Today, "CONSIGNACAO", c.Id);
        }
    }

    public static string DescricaoStatus(string status)
    {
        switch (status)
        {
            case "A": return "Aberta";
            case "F": return "Finalizada";
            case "C": return "Cancelada";
            default: return status;
        }
    }

    private static DateTime? LerData(object valor)
    {
        if (valor == null || valor == DBNull.Value) return null;
        string texto = valor.ToString();
        if (DateTime.TryParseExact(texto, FormatoData, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime data))
            return data;
        if (DateTime.TryParse(texto, out data))
            return data;
        return null;
    }
}
