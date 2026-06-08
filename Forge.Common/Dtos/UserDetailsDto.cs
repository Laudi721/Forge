namespace Forge.Common.Dtos
{
    /// <summary>
    /// Pełny widok użytkownika do edycji — zawiera RoleIds zamiast nazw ról
    /// (UserDto jest projekcją listy i niesie nazwy do wyświetlenia, nie ID).
    /// </summary>
    public class UserDetailsDto
    {
        public int Id { get; set; }
        public string Login { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsArchive { get; set; }
        public IReadOnlyList<int> RoleIds { get; set; } = Array.Empty<int>();
    }
}
