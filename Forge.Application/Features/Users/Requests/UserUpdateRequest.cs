namespace Forge.Application.Features.Users.Requests
{
    public class UserUpdateRequest
    {
        public string Login { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Hasło opcjonalne — null/pusty oznacza "nie zmieniaj hasła".
        /// </summary>
        public string? Password { get; set; }

        public IReadOnlyList<int> RoleIds { get; set; } = Array.Empty<int>();
    }
}
