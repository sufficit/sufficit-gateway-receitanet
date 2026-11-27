using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Sufficit.Gateway.ReceitaNet.Parameters
{
    public class TicketParameters : ContractAndContactParameters
    {
        [JsonPropertyName("motivoos")]
        public string Reason { get; set; } = default!;

        [JsonPropertyName("ocorrenciatipo")]
        [JsonConverter(typeof(JsonIntEnumConverter<TicketEnum>))]
        public TicketEnum Kind { get; set; }

        [JsonPropertyName("subtipo_id")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? SubtypeId { get; set; }
    }
}
