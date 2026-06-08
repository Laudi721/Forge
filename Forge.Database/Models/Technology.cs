using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Forge.Database.SoftDelete;

namespace Forge.Database.Models
{
    [Table("Technologies")]
    public class Technology : ISoftDeletable
    {
        [Key]
        public int Id { get; set; }

        public string Name { get; set; }

        public string Description { get; set; }

        /// <summary>
        /// Produkt, który ta technologia wytwarza. Jeden produkt na technologię —
        /// wcześniejsza m:n została spłaszczona do 1:n.
        /// </summary>
        public int ProductId { get; set; }

        public Product Product { get; set; }

        public List<OperationTechnology> Operations { get; set; } = new List<OperationTechnology>();

        public bool IsDeleted { get; set; }

        public DateTime? DeletedTime { get; set; }
    }
}
