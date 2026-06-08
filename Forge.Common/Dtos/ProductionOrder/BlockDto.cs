using System;
using System.Collections.Generic;
using System.Text;

namespace Forge.Common.Dtos.ProductionOrder
{
    public class BlockDto
    {
        public int Id { get; set; }

        public DateTime StartDateTimeUtc { get; set; }

        public DateTime EndDateTimeUtc { get; set; }

        public WorkStationDto WorkStation { get; set; }

        public List<BlockProductDto> BlockProduct { get; set; }
    }
}
