using System;
using System.Collections.Generic;
using System.Text;

namespace Forge.Common.Dtos.Technology
{
    public class OperationTechnologyDto
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string Description { get; set; }

        public OperationTypeDto OperationType { get; set; }

        public decimal ProductionRate { get; set; }

        /// <summary>
        /// Planowany czas produkcji jednej jednostki produktu wyjściowego, w sekundach.
        /// </summary>
        public decimal PlannedUnitTimeSeconds { get; set; }

        public int? OutputProductId { get; set; }

        public ProductDto OutputProduct { get; set; }

        public decimal? OutputQuantity { get; set; }

        public List<OperationTechnologyProductDto> Inputs { get; set; } = new List<OperationTechnologyProductDto>();

        /// <summary>
        /// Identyfikatory operacji poprzedzających (graf zależności w obrębie technologii).
        /// </summary>
        public List<int> PreviousOperationIds { get; set; } = new List<int>();

        public List<WorkStationDto> WorkStations { get; set; }
    }
}
