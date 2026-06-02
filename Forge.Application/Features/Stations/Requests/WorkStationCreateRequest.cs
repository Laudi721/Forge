using System.Collections.Generic;

namespace Forge.Application.Features.Stations.Requests
{
    public class WorkStationCreateRequest
    {
        public string Name { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;

        public List<int> OperationTypeIds { get; set; } = new();
    }
}
