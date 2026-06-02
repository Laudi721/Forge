using System;
using System.Collections.Generic;
using System.Text;

namespace Forge.Application.Features.Stations.Requests
{
    public class WorkStationUpdateRequest
    {
        public string Name { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;

        public List<int> OperationTypeIds { get; set; } = new();
    }
}
