using System;
using System.Collections.Generic;
using System.Text;

namespace Forge.Common.Dtos.ProductionOrder
{
    public class ProductionOrderProductDto
    {
        public int Id { get; set; }

        public ProductDto Product { get; set; }

        public decimal Quantity { get; set; }
    }
}
