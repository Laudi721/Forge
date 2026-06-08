using System.Globalization;
using System.Linq;
using Forge.Application.Features.Technologies.Requests;

namespace Forge.Application.Features.Technologies.Commands
{
    public sealed record CreateTechnologyCommand(TechnologyCreateRequest Dto) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class CreateTechnologyCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<CreateTechnologyCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(CreateTechnologyCommand request, CancellationToken cancellationToken)
        {
            var dto = request.Dto;
            var name = dto.Name.Trim();
            var description = (dto.Description ?? string.Empty).Trim();

            // Unikalność nazwy — globalny constraint w bazie liczy się tylko dla nieusuniętych,
            // więc walidujemy tak samo na warstwie aplikacji, by zwrócić sensowny komunikat.
            var nameTaken = await context.Set<Technology>()
                .AnyAsync(t => t.Name == name, cancellationToken);

            if (nameTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Technologia o nazwie '{name}' już istnieje.");

            var validationResult = await LoadAndValidateAsync(dto.ProductId, dto.Operations, context, cancellationToken);

            if (validationResult.error is not null)
                return OperationResult<MediatR.Unit>.BadRequest(validationResult.error);

            var productsMap = validationResult.productsMap!;
            var operationTypesMap = validationResult.operationTypesMap!;
            var workStationsMap = validationResult.workStationsMap!;

            // Najpierw mapujemy wszystkie operacje (jeszcze bez predecesorów) i podpinamy
            // pod technologię. Predecesory wiążemy po `clientId` w drugim przebiegu, dzięki
            // czemu obie strony relacji są już znanymi instancjami w trackerze EF.
            var operationsByClientId = new Dictionary<string, OperationTechnology>();
            var operations = new List<OperationTechnology>(dto.Operations.Count);

            foreach (var op in dto.Operations)
            {
                var entity = MapOperation(op, productsMap, operationTypesMap, workStationsMap);

                operations.Add(entity);

                if (!string.IsNullOrWhiteSpace(op.ClientId))
                    operationsByClientId[op.ClientId!] = entity;
            }

            WirePredecessors(dto.Operations, operations, operationsByClientId);

            var technology = new Technology
            {
                Name = name,
                Description = description,
                Product = productsMap[dto.ProductId],
                Operations = operations
            };

            context.Set<Technology>().Add(technology);

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.Technologies, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, $"Technologia '{name}' została utworzona.");
        }

        /// <summary>
        /// Drugi przebieg: na bazie clientId-ów w payloadzie buduje listę `Predecessors`
        /// w każdej encji operacji. Walidator wcześniej zagwarantował unikalność/spójność
        /// clientId-ów i brak cykli, więc tu po prostu mapujemy referencje.
        /// </summary>
        internal static void WirePredecessors(
            List<OperationTechnologyRequest> requests,
            List<OperationTechnology> entities,
            Dictionary<string, OperationTechnology> entityByClientId)
        {
            for (var i = 0; i < requests.Count; i++)
            {
                var req = requests[i];

                if (req.PreviousClientIds.Count == 0) 
                    continue;
                    
                var entity = entities[i];

                foreach (var prevClientId in req.PreviousClientIds)
                {
                    if (entityByClientId.TryGetValue(prevClientId, out var prev))
                        entity.PreviousOperations.Add(prev);
                }
            }
        }

        internal static OperationTechnology MapOperation(
            OperationTechnologyRequest op,
            Dictionary<int, Product> productsMap,
            Dictionary<int, OperationType> operationTypesMap,
            // WorkStation.Id jest typu short — front i tak wysyła `int`, więc kastujemy na granicy.
            Dictionary<short, WorkStation> workStationsMap)
        {
            // Ujednolicona kolekcja produktów operacji — wejścia mają IsOutputProduct=false,
            // produkt wyjściowy (jeśli jest) dorzucamy jako jeden wpis z IsOutputProduct=true.
            var products = op.InputProductIds.Select(pid => new OperationTechnologyProduct
            {
                Product = productsMap[pid],
                Quantity = op.InputQuantities[pid.ToString(CultureInfo.InvariantCulture)],
                IsOutputProduct = false
            }).ToList();

            if (op.OutputProductId.HasValue)
            {
                products.Add(new OperationTechnologyProduct
                {
                    Product = productsMap[op.OutputProductId.Value],
                    Quantity = op.OutputQuantity ?? 0m,
                    IsOutputProduct = true
                });
            }

            return new OperationTechnology
            {
                Name = op.Name.Trim(),
                Description = (op.Description ?? string.Empty).Trim(),
                OperationType = operationTypesMap[op.OperationTypeId],
                ProductionRate = op.ProductionRate,
                PlannedUnitTimeSeconds = op.PlannedUnitTimeSeconds,
                WorkStations = op.WorkStationIds.Select(id => workStationsMap[(short)id]).ToList(),
                OperationProducts = products
            };
        }

        /// <summary>
        /// Ładuje produkty/typy operacji/stanowiska jednym pakietem zapytań i sprawdza,
        /// czy wszystkie ID-y wskazane w payloadzie istnieją w bazie. Zwraca mapy do podpięcia
        /// trackowanych encji do nowego/aktualizowanego agregatu.
        /// </summary>
        internal static async Task<(string? error,
            Dictionary<int, Product>? productsMap,
            Dictionary<int, OperationType>? operationTypesMap,
            Dictionary<short, WorkStation>? workStationsMap)> LoadAndValidateAsync(
                int technologyProductId,
                List<OperationTechnologyRequest> operations,
                ForgeDbContext context,
                CancellationToken cancellationToken)
        {
            var allProductIds = new HashSet<int> { technologyProductId };

            foreach (var op in operations)
            {
                if (op.OutputProductId.HasValue) 
                    allProductIds.Add(op.OutputProductId.Value);

                foreach (var pid in op.InputProductIds) allProductIds.Add(pid);
            }

            var products = await context.Set<Product>()
                .Where(p => allProductIds.Contains(p.Id))
                .ToListAsync(cancellationToken);
            
            if (products.Count != allProductIds.Count)
                return ("Jeden lub więcej wskazanych produktów nie istnieje.", null, null, null);

            var operationTypeIds = operations.Select(o => o.OperationTypeId).Distinct().ToList();
            var operationTypes = await context.Set<OperationType>()
                .Where(t => operationTypeIds.Contains(t.Id))
                .ToListAsync(cancellationToken);
            
            if (operationTypes.Count != operationTypeIds.Count)
                return ("Jeden lub więcej wskazanych typów operacji nie istnieje.", null, null, null);

            var workStationIds = operations.SelectMany(o => o.WorkStationIds).Distinct().ToList();
            var workStations = workStationIds.Count == 0
                ? new List<WorkStation>()
                : await context.Set<WorkStation>()
                    .Include(w => w.OperationTypes)
                    .Where(w => workStationIds.Contains(w.Id))
                    .ToListAsync(cancellationToken);
            
            if (workStations.Count != workStationIds.Count)
                return ("Jedno lub więcej wskazanych stanowisk nie istnieje.", null, null, null);

            // Spójność typ↔stanowisko: każde wskazane stanowisko musi obsługiwać typ operacji,
            // do której zostało przypisane (ten sam constraint co na froncie).
            var workStationsById = workStations.ToDictionary(w => w.Id);
            
            foreach (var op in operations)
                foreach (var wsId in op.WorkStationIds)
                {
                    var ws = workStationsById[(short)wsId];
                    
                    if (ws.OperationTypes.All(t => t.Id != op.OperationTypeId))
                        return ($"Stanowisko '{ws.Name}' nie obsługuje wybranego typu operacji.", null, null, null);
                }

            return (null,
                products.ToDictionary(p => p.Id),
                operationTypes.ToDictionary(t => t.Id),
                workStationsById);
        }
    }
}
