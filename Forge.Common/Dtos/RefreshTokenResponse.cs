using System.Collections.Generic;

namespace Forge.Common.Dtos
{
    public class RefreshTokenResponse
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiresAtUtc { get; set; }
        public List<string> Claims { get; set; } = new();
    }
}
