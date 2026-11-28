using Biblion.DAL;
using Biblion.Entities;
using System;
using System.Security.Cryptography;

namespace Biblion.Services
{
    /// <summary>
    /// Senhas com hash PBKDF2 (com "sal" aleatório). O banco guarda só o hash, nunca a senha.
    /// Formato salvo: PBKDF2$iterações$sal(base64)$hash(base64)
    /// </summary>
    internal static class Senha
    {
        private const int Iteracoes = 100000;
        private const string Prefixo = "PBKDF2$";

        public static string GerarHash(string senha)
        {
            byte[] sal = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(sal);
            }
            byte[] hash = Derivar(senha, sal, Iteracoes);
            return $"{Prefixo}{Iteracoes}${Convert.ToBase64String(sal)}${Convert.ToBase64String(hash)}";
        }

        public static bool EhHash(string valor) => valor != null && valor.StartsWith(Prefixo);

        /// <summary>
        /// Confere a senha digitada com o valor salvo. Aceita senhas antigas em texto puro
        /// (para não bloquear quem já estava cadastrado); essas são convertidas em hash no login.
        /// </summary>
        public static bool Conferir(string senhaDigitada, string valorSalvo)
        {
            if (string.IsNullOrEmpty(valorSalvo)) return false;

            if (!EhHash(valorSalvo))
            {
                return senhaDigitada == valorSalvo;
            }

            string[] partes = valorSalvo.Split('$');
            if (partes.Length != 4 || !int.TryParse(partes[1], out int iteracoes)) return false;

            byte[] sal = Convert.FromBase64String(partes[2]);
            byte[] esperado = Convert.FromBase64String(partes[3]);
            byte[] calculado = Derivar(senhaDigitada, sal, iteracoes);

            // Comparação em tempo constante
            if (calculado.Length != esperado.Length) return false;
            int diferenca = 0;
            for (int i = 0; i < esperado.Length; i++) diferenca |= calculado[i] ^ esperado[i];
            return diferenca == 0;
        }

        private static byte[] Derivar(string senha, byte[] sal, int iteracoes)
        {
            using (var pbkdf2 = new Rfc2898DeriveBytes(senha ?? "", sal, iteracoes, HashAlgorithmName.SHA256))
            {
                return pbkdf2.GetBytes(32);
            }
        }
    }

    /// <summary>
    /// Registro de auditoria: quem fez o quê, em qual tabela e quando.
    /// Falhas ao auditar nunca interrompem a operação principal.
    /// </summary>
    internal static class Auditoria
    {
        public static void Registrar(string acao, string tabela, int? registroId, string detalhes = "")
        {
            try
            {
                Banco.Executar(
                    "INSERT INTO tbauditoria (data, usuario, acao, tabela, registro_id, detalhes) VALUES (@d, @u, @a, @t, @r, @x)",
                    "@d", DateTime.Now.ToString(Banco.FormatoDataHora),
                    "@u", string.IsNullOrEmpty(Globais.usuarioLogin) ? "sistema" : Globais.usuarioLogin,
                    "@a", acao,
                    "@t", tabela,
                    "@r", registroId,
                    "@x", detalhes ?? "");
            }
            catch
            {
                // auditoria é complementar: se falhar, não impede o uso do sistema
            }
        }
    }
}
