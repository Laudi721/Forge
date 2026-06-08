using System;
using System.Collections.Generic;
using System.Text;

namespace Forge.Common.Dtos.Technology
{
    public class TechnologyDto
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string Description { get; set; }

        /// <summary>
        /// Produkt, który ta technologia wytwarza (1:1, wcześniej była m:n).
        /// </summary>
        public int ProductId { get; set; }

        public ProductDto Product { get; set; }

        public List<OperationTechnologyDto> Operations { get; set; } = new List<OperationTechnologyDto>();
    }
}
