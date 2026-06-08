using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using Forge.Common.Dtos;
using Forge.Database.SoftDelete;

namespace Forge.Database.Models
{
    [Table("Products")]
    public class Product : ISoftDeletable
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string Code { get; set; }

        public Unit Unit { get; set; }

        public int UnitId { get; set; }

        public bool IsDeleted { get; set; }

        public DateTime? DeletedTime { get; set; }

        public List<OperationTechnologyProduct> OperationTechnologyProducts { get; set; } = new List<OperationTechnologyProduct>();
    }
}
