using System.Collections.Generic;

namespace Forge.Common.Dtos
{
    public class ClaimDefinitionDto
    {
        public string Key { get; set; } = string.Empty;

        public string AreaKey { get; set; } = string.Empty;

        public string Area { get; set; } = string.Empty;

        public string Action { get; set; } = string.Empty;
    }

    public class ClaimsByAreaDto
    {
        public string AreaKey { get; set; } = string.Empty;

        public string Area { get; set; } = string.Empty;

        public List<ClaimDefinitionDto> Items { get; set; } = new();
    }
}
