namespace Forge.Common.Dtos.Technology
{
    /// <summary>
    /// Pozycja "produkt wejściowy" operacji technologii — produkt + ilość.
    /// </summary>
    public class OperationTechnologyProductDto
    {
        public int ProductId { get; set; }

        public ProductDto Product { get; set; }

        public decimal Quantity { get; set; }
    }
}
