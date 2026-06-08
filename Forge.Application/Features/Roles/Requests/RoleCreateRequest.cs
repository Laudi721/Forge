using System.Collections.Generic;

namespace Forge.Application.Features.Roles.Requests
{
    public class RoleCreateRequest
    {
        public string Name { get; set; } = string.Empty;
        public List<string> Claims { get; set; } = new();
    }
}
