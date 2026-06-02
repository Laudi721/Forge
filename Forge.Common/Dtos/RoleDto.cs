using System.Collections.Generic;

namespace Forge.Common.Dtos
{
    public class RoleDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int UsersCount { get; set; }

        public bool IsArchive { get; set; }

        public List<string> Claims { get; set; } = new();

        public bool CanBeDeleted { get; set; } 
    }
}
