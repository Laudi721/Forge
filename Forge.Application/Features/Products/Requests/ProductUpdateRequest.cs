namespace Forge.Application.Features.Products.Requests
{
    public class ProductUpdateRequest
    {
        public string Name { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;

        public int UnitId { get; set; }
    }
}
