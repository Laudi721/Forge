using System.Collections.Generic;

namespace Forge.Application.Features.Technologies.Requests
{
    public class TechnologyCreateRequest
    {
        /// <summary>
        /// nazwa technologii
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// opis technlogii
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Produkt, który technologia wytwarza.
        /// </summary>
        public int ProductId { get; set; }

        /// <summary>
        /// operacje technologii. Kolejność w liście determinuje kolejność operacji w technologii, ale predecesorów łączymy po `clientId`, więc mogą być w dowolnej kolejności.
        /// </summary>
        public List<OperationTechnologyRequest> Operations { get; set; } = new();
    }
}
