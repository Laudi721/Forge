using System;
using System.Collections.Generic;
using System.Text;

namespace Forge.Common.Dtos.ProductionOrder
{
    public class OperationDto
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public DateTime StartDateTimeUtc { get; set; }

        public DateTime EndDateTimeUtc { get; set; }

        public List<OperationProductDto> OperationProducts { get; set; } = new List<OperationProductDto>();

        public WorkStationDto WorkStation { get; set; }

        public List<OperationDto> NextOperations { get; set; } = new List<OperationDto>();

        public List<OperationDto> PreviousOperations { get; set; } = new List<OperationDto>();

        public List<BlockDto> Blocks { get; set; } = new List<BlockDto>();
    }
}
