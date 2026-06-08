using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Forge.Database.Models
{
    /// <summary>
    /// Pozycja "produkt wejściowy" operacji technologii — para produkt + ilość.
    /// Każda operacja może mieć wiele wejść; encja żyje i ginie razem z rodzicem
    /// (cascade delete konfigurowane w ForgeDbContext).
    /// </summary>
    [Table("OperationTechnologyProducts")]
    public class OperationTechnologyProduct
    {
        [Key]
        public int Id { get; set; }

        public int OperationTechnologyId { get; set; }

        public OperationTechnology OperationTechnology { get; set; }

        public int ProductId { get; set; }

        public Product Product { get; set; }

        public decimal Quantity { get; set; }

        public bool IsOutputProduct { get; set; }
    }
}
