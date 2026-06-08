using System.Collections.Generic;

namespace Forge.Common.Dtos
{
    public class LoginResponse
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public int? UserId { get; set; }
        public string? Login { get; set; }
        public string? Name { get; set; }
        public string? Token { get; set; }
        public DateTime? ExpiresAtUtc { get; set; }
        public UserPreferencesDto? Preferences { get; set; }
        public List<string> Claims { get; set; } = new();
    }
}
