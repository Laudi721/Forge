using System;
using System.Collections.Generic;
using System.Text;
using Forge.Common.Enums;

namespace Forge.Common.Dtos.ProductionOrder
{
    public class ProductionOrderDto
    {
        public int Id { get; set; }

        public string OrderNumber { get; set; }

        public List<ContractorDto> Contractors { get; set; } = new List<ContractorDto>();

        public List<ProductionOrderProductDto> ProductionOrderProducts { get; set; } = new List<ProductionOrderProductDto>();

        public List<OperationDto> Operations { get; set; } = new List<OperationDto>();

        public DateTime StartDateTimeUtc { get; set; }

        public DateTime EndDateTimeUtc { get; set; }

        public ProductionOrderStatus Status { get; set; }
    }
}
