using System.Collections.Generic;
using Forge.Database.Models;

namespace Forge.Application.Common
{
    public record TokenResult(string Token, DateTime ExpiresAtUtc);

    public interface ITokenService
    {
        /// <summary>
        /// Tworzy podpisany JWT dla użytkownika. Claimy uprawnień (`permission`) są wpisywane do
        /// tokenu — żądania chronione politykami nie wymagają dodatkowego zapytania do DB.
        /// </summary>
        TokenResult CreateToken(User user, string sessionId, IEnumerable<string> permissionClaims);

        /// <summary>
        /// Token lifetime configured via Jwt:ExpiresMinutes. Used to align session TTL with token TTL.
        /// </summary>
        TimeSpan TokenLifetime { get; }
    }
}
