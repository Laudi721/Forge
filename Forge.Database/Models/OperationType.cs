using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using Forge.Database.SoftDelete;

namespace Forge.Database.Models
{
    [Table("OpeartionTypes")]
    public class OperationType : ISoftDeletable
    {
        [Key]
        public int Id { get; set; }

        public string Name { get; set; }

        public List<WorkStation> WorkStations { get; set; } = new List<WorkStation>();

        public bool IsDeleted { get; set; }

        public DateTime? DeletedTime { get; set; }

        public List<OperationTechnology> OperationTechnologies { get; set; } = new List<OperationTechnology>();
    }
}
