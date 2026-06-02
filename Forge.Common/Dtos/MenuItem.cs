namespace Forge.Common.Dtos
{
    public class MenuItem
    {
        public string MenuName { get; set; } = string.Empty;
        public MenuItemType Type { get; set; }
        public string? Icon { get; set; }
        public string? Controller { get; set; }
        public string? Action { get; set; }
        public string? Route { get; set; }
        /// <summary>
        /// Klucze claimów, z których przynajmniej jeden musi posiadać użytkownik, aby zobaczyć pozycję.
        /// Pusta lista = widoczne dla wszystkich zalogowanych.
        /// </summary>
        public List<string> Claims { get; set; } = new();
        public List<MenuItem> Children { get; set; } = new();
    }
}
