using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Forge.Database.SoftDelete;

namespace Forge.Database.Models
{
    [Table("Contractors")]
    public class Contractor : ISoftDeletable
    {
        [Key]
        public int Id { get; set; }

        public string Name { get; set; }

        public string Code { get; set; }

        public bool IsDeleted { get; set; }

        public DateTime? DeletedTime { get; set; }
    }
}
