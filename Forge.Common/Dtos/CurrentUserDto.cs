using System.Collections.Generic;

namespace Forge.Common.Dtos
{
    public class CurrentUserDto
    {
        public int UserId { get; set; }
        public string Login { get; set; } = string.Empty;
        public string? Name { get; set; }
        public List<string> Claims { get; set; } = new();
    }
}
