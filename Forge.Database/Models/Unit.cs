using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using Forge.Database.SoftDelete;

namespace Forge.Database.Models
{
    public class Unit : ISoftDeletable
    {
        [Key]
        public int Id { get; set; }

        public string Name { get; set; }

        public string Code { get; set; }

        public List<Product> Products { get; set; }

        public bool IsDeleted { get; set; }

        public DateTime? DeletedTime { get; set; }
    }
}
