using System.Collections.Generic;

namespace Forge.Common.Dtos
{
    public class WorkStationDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;

        public bool IsArchive { get; set; }

        public List<OperationTypeDto> OperationTypes { get; set; } = new();
    }
}
