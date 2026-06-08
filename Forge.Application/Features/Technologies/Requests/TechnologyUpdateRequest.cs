using System.Collections.Generic;

namespace Forge.Application.Features.Technologies.Requests
{
    public class TechnologyUpdateRequest
    {
        /// <summary>
        /// Nazwa technologii
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// opis technologii
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// produkt wytwarzany przez technologiê
        /// </summary>
        public int ProductId { get; set; }

        /// <summary>
        /// operacje techmologii
        /// </summary>
        public List<OperationTechnologyRequest> Operations { get; set; } = new();
    }
}
