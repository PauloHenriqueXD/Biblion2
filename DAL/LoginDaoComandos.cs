using System;
using System.Data.SQLite;

namespace Biblion.DAL
{
    class LoginDaoComandos
    {
        public bool tem = false;
        public string mensagem = "";
        public int nivel = 0; // nível de acesso do usuário logado

        public bool verificarLogin(string login, string senha)
        {
            tem = false;

            try
            {
                // Antes a conexão e o DataReader nunca eram fechados, o que podia deixar o
                // arquivo do SQLite bloqueado ("database is locked"). Agora tudo é liberado com using.
                using (var conexao = new Conexao())
                using (var cmd = conexao.CriarComando(
                    // Apenas usuários com status Ativo (A) podem entrar; antes, usuários Bloqueados/Cancelados conseguiam logar.
                    "SELECT acesso FROM tbusuarios WHERE login = @login AND senha = @senha AND status = 'A'"))
                {
                    cmd.Parameters.AddWithValue("@login", login);
                    cmd.Parameters.AddWithValue("@senha", senha);

                    using (var dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            tem = true;
                            nivel = Convert.ToInt32(dr["acesso"]);
                        }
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
