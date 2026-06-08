using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Forge.Database.SoftDelete;

namespace Forge.Database.Models
{
    [Table("OperationTechnologies")]
    public class OperationTechnology : ISoftDeletable
    {
        [Key]
        public int Id { get; set; }

        public string Name { get; set; }

        public string Description { get; set; }

        public int OperationTypeId { get; set; }

        public OperationType OperationType { get; set; }

        public decimal ProductionRate { get; set; }

        /// <summary>
        /// Planowany czas produkcji jednej jednostki produktu wyjściowego, w sekundach.
        /// </summary>
        public decimal PlannedUnitTimeSeconds { get; set; }

        public List<OperationTechnologyProduct> OperationProducts { get; set; } = new List<OperationTechnologyProduct>();

        /// <summary>
        /// Operacje poprzedzające — wejście do tej operacji w grafie technologii.
        /// </summary>
        public List<OperationTechnology> PreviousOperations { get; set; } = new List<OperationTechnology>();

        /// <summary>
        /// Operacje następujące po tej operacji w grafie technologii (inverse Predecessors).
        /// </summary>
        public List<OperationTechnology> NextOperations { get; set; } = new List<OperationTechnology>();

        public List<WorkStation> WorkStations { get; set; } = new List<WorkStation>();

        public int TechnologyId { get; set; }

        public Technology Technology { get; set; }

        public bool IsDeleted { get; set; }

        public DateTime? DeletedTime { get; set; }
    }
}
