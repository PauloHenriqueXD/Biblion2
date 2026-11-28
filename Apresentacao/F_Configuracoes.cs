using Biblion.DAL;
using Biblion.Services;
using System.Windows.Forms;

namespace Biblion.Apresentacao
{
    /// <summary>Configurações gerais (empréstimos, multas, estoque e backup).</summary>
    internal static class F_Configuracoes
    {
        public static void Abrir(IWin32Window dono)
        {
            var d = new F_Dialogo("Configurações do Sistema");
            d.Texto("Empréstimos e multas");
            var prazo = d.Numero("Prazo padrão do empréstimo (dias)", Configuracao.Inteiro("prazo_emprestimo_dias", 14), 1, 365);
            var multa = d.Numero("Multa por dia de atraso (R$)", Configuracao.Decimal("multa_dia", 1), 0, 1000, 2);
            var renov = d.Numero("Máximo de renovações por empréstimo", Configuracao.Inteiro("max_renovacoes", 2), 0, 20);
            var maxEmp = d.Numero("Máximo de empréstimos simultâneos por cliente", Configuracao.Inteiro("max_emprestimos_cliente", 3), 1, 50);
            var bloquear = d.Opcao("Bloquear novos empréstimos para clientes com atraso ou multa em aberto", Configuracao.Booleano("bloquear_cliente_atraso"));

            d.Texto("Estoque");
            var negativo = d.Opcao("Permitir vender/consignar sem estoque (saldo negativo)", Configuracao.Booleano("permitir_estoque_negativo"));

            d.Texto("Backup");
            var backup = d.Opcao("Fazer backup automático ao abrir o sistema", Configuracao.Booleano("backup_automatico"));
            var manter = d.Numero("Quantidade de backups a manter", Configuracao.Inteiro("backup_manter", 10), 1, 365);

            if (d.ShowDialog(dono) != DialogResult.OK) return;

            Configuracao.Gravar("prazo_emprestimo_dias", ((int)prazo.Value).ToString());
            Configuracao.Gravar("multa_dia", multa.Value);
            Configuracao.Gravar("max_renovacoes", ((int)renov.Value).ToString());
            Configuracao.Gravar("max_emprestimos_cliente", ((int)maxEmp.Value).ToString());
            Configuracao.Gravar("bloquear_cliente_atraso", bloquear.Checked ? "1" : "0");
            Configuracao.Gravar("permitir_estoque_negativo", negativo.Checked ? "1" : "0");
            Configuracao.Gravar("backup_automatico", backup.Checked ? "1" : "0");
            Configuracao.Gravar("backup_manter", ((int)manter.Value).ToString());
            Auditoria.Registrar("ALTERAR", "tbconfiguracoes", null, "Configurações do sistema alteradas");
            Ui.Info("Configurações salvas!");
        }
    }
}
