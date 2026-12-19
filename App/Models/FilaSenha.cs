using MongoDB.Bson.Serialization.Attributes;

namespace App.Models
{
    /// <summary>Documento da coleção FilaSenha.</summary>
    public class FilaSenha
    {
        /// <summary>Dia + número (ex.: 2026-12-19:A001). Por ser o _id, o banco recusa senha repetida.</summary>
        [BsonId]
        public string Id { get; set; } = "";
        public string Dia { get; set; } = "";
        public string Tipo { get; set; } = "";
        public int Sequencia { get; set; }
        public string Numero { get; set; } = "";
        public string? Nome { get; set; }
        /// <summary>0 = preferencial, 1 = demais.</summary>
        public int Prioridade { get; set; }
        public string Status { get; set; } = Esperando;
        public DateTime CriadaEm { get; set; }
        public int? Guiche { get; set; }
        public DateTime? ChamadaEm { get; set; }
        /// <summary>Quando o atendimento começou; não muda ao chamar de novo.</summary>
        public DateTime? AtendidaEm { get; set; }
        public int Chamadas { get; set; }

        public const string Esperando = "Esperando";
        public const string Atendendo = "Atendendo";
        public const string Encerrada = "Encerrada";
    }
}
