using System.Text.Json.Serialization;

namespace Sufficit.Gateway.ReceitaNet.Responses
{
    public sealed class OpenTicket
    {
        [JsonPropertyName("idSuporte")]
        public int TicketId { get; set; }

        [JsonPropertyName("numero")]
        public int Number { get; set; }

        [JsonPropertyName("data")]
        public string? Date { get; set; }

        [JsonPropertyName("hora")]
        public string? Time { get; set; }

        [JsonPropertyName("tipo")]
        public int Kind { get; set; }

        [JsonPropertyName("protocolo")]
        public long? Protocol { get; set; }

        [JsonPropertyName("descricao")]
        public string? Description { get; set; }

        [JsonPropertyName("subtipo_id")]
        public int? SubtypeId { get; set; }

        [JsonPropertyName("subtipo")]
        public string? Subtype { get; set; }

        [JsonPropertyName("existeChamadoPendenteIntegracao")]
        public int PendingIntegrationTicket { get; set; }

        [JsonPropertyName("solucao_preenchida")]
        public bool HasSolution { get; set; }

        [JsonPropertyName("solucao")]
        public string? Solution { get; set; }
    }
}
