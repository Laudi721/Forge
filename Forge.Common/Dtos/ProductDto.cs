namespace Forge.Common.Dtos
{
    public class ProductDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;

        public UnitDto Unit { get; set; } = new();
    }
}
