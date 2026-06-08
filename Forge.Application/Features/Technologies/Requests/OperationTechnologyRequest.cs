using System.Collections.Generic;

namespace Forge.Application.Features.Technologies.Requests
{
    /// <summary>
    /// Pojedyncza operacja technologii w payloadzie zapisu.
    /// `InputQuantities` jest słownikiem ProductId(string)→ilość, bo tak wysyła front
    /// (FormRecord z Angulara serializuje klucze numeryczne jako stringi).
    /// </summary>
    public class OperationTechnologyRequest
    {
        /// <summary>
        /// nazwa operacji
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Opis
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// typ operacji
        /// </summary>
        public int OperationTypeId { get; set; }

        /// <summary>
        /// tempo produkcji na cykl
        /// </summary>
        public decimal ProductionRate { get; set; }

        /// <summary>
        /// planowany czas trwania cyklu w sekundach, czas trwania jednostki produkcyjnej, np. jednej sztuki
        /// </summary>
        public decimal PlannedUnitTimeSeconds { get; set; }

        /// <summary>
        /// Stanowiska, na których można wykonywać tę operację.
        /// </summary>
        public List<int> WorkStationIds { get; set; } = new();

        /// <summary>
        /// produkt wyjściowy
        /// </summary>
        public int? OutputProductId { get; set; }

        /// <summary>
        /// ilość produktu wyjściowego
        /// </summary>
        public decimal? OutputQuantity { get; set; }

        /// <summary>
        /// produkty wejsciowe
        /// </summary>
        public List<int> InputProductIds { get; set; } = new();

        /// <summary>
        /// ilosci produktow wejsciowych
        /// </summary>
        public Dictionary<string, decimal> InputQuantities { get; set; } = new();

        /// <summary>
        /// Identyfikator operacji w obrębie payloadu (UUID z frontu). Używany do
        /// rozwiązywania relacji `PreviousClientIds` na faktyczne ID rekordów.
        /// </summary>
        public string? ClientId { get; set; }

        /// <summary>
        /// Lista `ClientId` operacji poprzedzających w grafie technologii.
        /// </summary>
        public List<string> PreviousClientIds { get; set; } = new();
    }
}
