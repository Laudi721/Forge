using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using Forge.Common.Dtos;
using Forge.Database.SoftDelete;

namespace Forge.Database.Models
{
    [Table("WorkStation")]
    public class WorkStation : ISoftDeletable
    {
        [Key]
        public short Id { get; set; }

        public string Name { get; set; }

        public string Code { get; set; }

        public List<OperationType> OperationTypes { get; set; } = new List<OperationType>();

        public List<OperationTechnology> OperationTechnologies { get; set; } = new List<OperationTechnology>();

        public bool IsArchive { get; set; }

        public bool IsDeleted { get; set; }

        public DateTime? DeletedTime { get; set; }
    }
}
