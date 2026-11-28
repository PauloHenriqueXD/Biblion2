using Biblion.Services;
using System;
using System.Data.SQLite;

namespace Biblion.DAL
{
    class LoginDaoComandos
    {
        public bool tem = false;
        public string mensagem = "";
        public int nivel = 0;      // nível de acesso do usuário logado
        public int usuarioId = 0;
        public string nome = "";

        public bool verificarLogin(string login, string senha)
        {
            tem = false;

            try
            {
                int id = 0;
                string senhaSalva = null;

                // Busca só pelo login (a senha é conferida pelo hash em código).
                // Apenas usuários com status Ativo (A) podem entrar.
                using (var conexao = new Conexao())
                using (var cmd = conexao.CriarComando("SELECT id, nome, senha, acesso FROM tbusuarios WHERE login = @login AND status = 'A'"))
                {
                    cmd.Parameters.AddWithValue("@login", login);

                    using (var dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            string salva = dr["senha"].ToString();
                            if (Senha.Conferir(senha, salva))
                            {
                                tem = true;
                                id = Convert.ToInt32(dr["id"]);
                                nome = dr["nome"].ToString();
                                nivel = Convert.ToInt32(dr["acesso"]);
                                senhaSalva = salva;
                                break;
                            }
                        }
                    }
                }

                if (tem)
                {
                    usuarioId = id;

                    // Senhas antigas ainda em texto puro são convertidas em hash no primeiro login
                    if (!Senha.EhHash(senhaSalva))
                    {
                        Banco.Executar("UPDATE tbusuarios SET senha = @s WHERE id = @id", "@s", Senha.GerarHash(senha), "@id", id);
                    }
                }
            }
            catch (SQLiteException ex)
            {
                this.mensagem = "Erro com o Banco de dados! " + ex.Message;
            }
            return tem;
        }

        public string cadastrar(string email, string senha, string confSenha)
        {
            //comandos para inserir
            return mensagem;
        }
    }
}
