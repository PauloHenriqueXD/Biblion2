using System;
using System.Data;
using System.Linq;

namespace Biblion.DAL
{
    /// <summary>
    /// Cria/atualiza a estrutura do banco ao iniciar o sistema. Usa CREATE TABLE IF NOT EXISTS e
    /// só adiciona colunas que ainda não existem, então pode rodar sempre sem perder dados.
    /// </summary>
    internal static class Esquema
    {
        public static void Garantir()
        {
            Banco.Executar(@"
            CREATE TABLE IF NOT EXISTS tbconfiguracoes (
                chave VARCHAR(50) PRIMARY KEY NOT NULL,
                valor TEXT
            );

            CREATE TABLE IF NOT EXISTS tbfornecedores (
                guid VARCHAR(37) PRIMARY KEY NOT NULL,
                id INTEGER NOT NULL UNIQUE,
                nome VARCHAR(150) NOT NULL,
                documento VARCHAR(20),
                email VARCHAR(100),
                telefone VARCHAR(20),
                contato VARCHAR(100),
                cidade VARCHAR(100),
                observacao TEXT,
                status VARCHAR(1) NOT NULL DEFAULT 'A'
            );

            CREATE TABLE IF NOT EXISTS tbexemplares (
                guid VARCHAR(37) PRIMARY KEY NOT NULL,
                id INTEGER NOT NULL UNIQUE,
                livro_id INTEGER NOT NULL,
                codigo VARCHAR(30) NOT NULL UNIQUE,
                situacao VARCHAR(1) NOT NULL DEFAULT 'D',
                data_aquisicao VARCHAR(10),
                observacao TEXT
            );

            CREATE TABLE IF NOT EXISTS tbemprestimos (
                guid VARCHAR(37) PRIMARY KEY NOT NULL,
                id INTEGER NOT NULL UNIQUE,
                exemplar_id INTEGER NOT NULL,
                cliente_id INTEGER NOT NULL,
                data_emprestimo VARCHAR(10) NOT NULL,
                data_prevista VARCHAR(10) NOT NULL,
                data_devolucao VARCHAR(10),
                renovacoes INTEGER NOT NULL DEFAULT 0,
                multa REAL NOT NULL DEFAULT 0,
                status VARCHAR(1) NOT NULL DEFAULT 'A',
                observacao TEXT,
                usuario VARCHAR(20)
            );
            CREATE INDEX IF NOT EXISTS idx_emprestimos_status ON tbemprestimos (status);

            CREATE TABLE IF NOT EXISTS tbreservas (
                guid VARCHAR(37) PRIMARY KEY NOT NULL,
                id INTEGER NOT NULL UNIQUE,
                livro_id INTEGER NOT NULL,
                cliente_id INTEGER NOT NULL,
                data_reserva VARCHAR(10) NOT NULL,
                data_disponivel VARCHAR(10),
                status VARCHAR(1) NOT NULL DEFAULT 'A',
                observacao TEXT
            );

            CREATE TABLE IF NOT EXISTS tbestoque_movimentos (
                guid VARCHAR(37) PRIMARY KEY NOT NULL,
                id INTEGER NOT NULL UNIQUE,
                livro_id INTEGER NOT NULL,
                data VARCHAR(19) NOT NULL,
                tipo VARCHAR(1) NOT NULL,
                quantidade INTEGER NOT NULL,
                origem VARCHAR(20) NOT NULL,
                referencia INTEGER,
                fornecedor_id INTEGER,
                valor_unitario REAL NOT NULL DEFAULT 0,
                observacao TEXT,
                usuario VARCHAR(20)
            );
            CREATE INDEX IF NOT EXISTS idx_estoque_livro ON tbestoque_movimentos (livro_id);
            CREATE INDEX IF NOT EXISTS idx_estoque_origem ON tbestoque_movimentos (origem, referencia);

            CREATE TABLE IF NOT EXISTS tbvendas (
                guid VARCHAR(37) PRIMARY KEY NOT NULL,
                id INTEGER NOT NULL UNIQUE,
                cliente_id INTEGER,
                data VARCHAR(19) NOT NULL,
                forma_pagamento VARCHAR(20) NOT NULL,
                subtotal REAL NOT NULL DEFAULT 0,
                desconto REAL NOT NULL DEFAULT 0,
                total REAL NOT NULL DEFAULT 0,
                status VARCHAR(1) NOT NULL DEFAULT 'F',
                observacao TEXT,
                usuario VARCHAR(20)
            );

            CREATE TABLE IF NOT EXISTS tbvenda_itens (
                guid VARCHAR(37) PRIMARY KEY NOT NULL,
                id INTEGER NOT NULL UNIQUE,
                venda_id INTEGER NOT NULL,
                livro_id INTEGER NOT NULL,
                quantidade INTEGER NOT NULL,
                valor_unitario REAL NOT NULL DEFAULT 0
            );
            CREATE INDEX IF NOT EXISTS idx_venda_itens_venda ON tbvenda_itens (venda_id);

            CREATE TABLE IF NOT EXISTS tbfinanceiro (
                guid VARCHAR(37) PRIMARY KEY NOT NULL,
                id INTEGER NOT NULL UNIQUE,
                tipo VARCHAR(1) NOT NULL,
                descricao VARCHAR(200) NOT NULL,
                cliente_id INTEGER,
                fornecedor_id INTEGER,
                valor REAL NOT NULL,
                vencimento VARCHAR(10) NOT NULL,
                data_pagamento VARCHAR(10),
                status VARCHAR(1) NOT NULL DEFAULT 'A',
                origem VARCHAR(20) NOT NULL DEFAULT 'MANUAL',
                referencia INTEGER,
                observacao TEXT
            );
            CREATE INDEX IF NOT EXISTS idx_financeiro_origem ON tbfinanceiro (origem, referencia);

            CREATE TABLE IF NOT EXISTS tbauditoria (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                data VARCHAR(19) NOT NULL,
                usuario VARCHAR(20),
                acao VARCHAR(20) NOT NULL,
                tabela VARCHAR(50),
                registro_id INTEGER,
                detalhes TEXT
            );");

            // Colunas novas em tabelas que já existiam
            AdicionarColunaSeNaoExistir("tblivros", "preco", "REAL NOT NULL DEFAULT 0");
            AdicionarColunaSeNaoExistir("tblivros", "estoque_minimo", "INTEGER NOT NULL DEFAULT 0");

            // Configurações padrão (só grava se a chave ainda não existir)
            Configuracao.GarantirPadrao("prazo_emprestimo_dias", "14");
            Configuracao.GarantirPadrao("multa_dia", "1.00");
            Configuracao.GarantirPadrao("max_renovacoes", "2");
            Configuracao.GarantirPadrao("max_emprestimos_cliente", "3");
            Configuracao.GarantirPadrao("bloquear_cliente_atraso", "1");
            Configuracao.GarantirPadrao("permitir_estoque_negativo", "0");
            Configuracao.GarantirPadrao("backup_automatico", "1");
            Configuracao.GarantirPadrao("backup_manter", "10");
        }

        private static void AdicionarColunaSeNaoExistir(string tabela, string coluna, string definicao)
        {
            DataTable info = Banco.Consultar("PRAGMA table_info(" + tabela + ")");
            bool existe = info.AsEnumerable().Any(r => string.Equals(r["name"].ToString(), coluna, StringComparison.OrdinalIgnoreCase));
            if (!existe)
            {
                Banco.Executar($"ALTER TABLE {tabela} ADD COLUMN {coluna} {definicao}");
            }
        }
    }

    /// <summary>Leitura e gravação das configurações do sistema (tabela tbconfiguracoes).</summary>
    internal static class Configuracao
    {
        public static void GarantirPadrao(string chave, string valor)
        {
            Banco.Executar("INSERT OR IGNORE INTO tbconfiguracoes (chave, valor) VALUES (@c, @v)", "@c", chave, "@v", valor);
        }

        public static string Texto(string chave, string padrao = "")
        {
            object v = Banco.Escalar("SELECT valor FROM tbconfiguracoes WHERE chave = @c", "@c", chave);
            return v == null ? padrao : v.ToString();
        }

        public static int Inteiro(string chave, int padrao = 0)
        {
            return int.TryParse(Texto(chave), out int v) ? v : padrao;
        }

        public static decimal Decimal(string chave, decimal padrao = 0)
        {
            return decimal.TryParse(Texto(chave), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out decimal v) ? v : padrao;
        }

        public static bool Booleano(string chave) => Texto(chave) == "1";

        public static void Gravar(string chave, string valor)
        {
            Banco.Executar("INSERT OR REPLACE INTO tbconfiguracoes (chave, valor) VALUES (@c, @v)", "@c", chave, "@v", valor);
        }

        public static void Gravar(string chave, decimal valor)
        {
            Gravar(chave, valor.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
