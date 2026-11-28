using System;
using System.Collections.Generic;
using System.Linq;

namespace Biblion.Entities
{
    /// <summary>
    /// Consignação: livros entregues a um cliente/parceiro para venda.
    /// O cliente paga somente o que vender (descontada a comissão) e devolve o restante.
    /// Status: A = Aberta | F = Finalizada (acerto feito) | C = Cancelada
    /// </summary>
    public class Consignacoes
    {
        public int Id { get; set; }
        public int ClienteId { get; set; }
        public string ClienteNome { get; set; }       // apenas para exibição (vem do JOIN com tbcliente)
        public DateTime DataSaida { get; set; }
        public DateTime DataPrevistaAcerto { get; set; }
        public DateTime? DataAcerto { get; set; }
        public decimal Comissao { get; set; }          // percentual de comissão do consignatário (ex.: 30 = 30%)
        public string Observacao { get; set; }
        public string Status { get; set; }

        public List<ConsignacaoItens> Itens { get; set; } = new List<ConsignacaoItens>();

        // Totais calculados a partir dos itens
        public int TotalLivros => Itens.Sum(i => i.Quantidade);
        public int TotalPendentes => Itens.Sum(i => i.Pendente);
        public decimal ValorConsignado => Itens.Sum(i => i.Quantidade * i.ValorUnitario);
        public decimal ValorVendido => Itens.Sum(i => i.SubtotalVendido);
        public decimal ValorComissao => Math.Round(ValorVendido * Comissao / 100m, 2);
        public decimal ValorReceber => ValorVendido - ValorComissao;

        public Consignacoes() { }
    }

    public class ConsignacaoItens
    {
        public int Id { get; set; }
        public int ConsignacaoId { get; set; }
        public int LivroId { get; set; }
        public string LivroTitulo { get; set; }        // apenas para exibição
        public int Quantidade { get; set; }
        public int QuantidadeVendida { get; set; }
        public int QuantidadeDevolvida { get; set; }
        public decimal ValorUnitario { get; set; }

        public int Pendente => Quantidade - QuantidadeVendida - QuantidadeDevolvida;
        public decimal SubtotalVendido => QuantidadeVendida * ValorUnitario;

        public ConsignacaoItens() { }
    }
}
