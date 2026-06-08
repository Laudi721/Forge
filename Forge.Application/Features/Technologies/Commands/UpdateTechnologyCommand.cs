using System.Linq;
using Forge.Application.Features.Technologies.Requests;

namespace Forge.Application.Features.Technologies.Commands
{
    public sealed record UpdateTechnologyCommand(int Id, TechnologyUpdateRequest Dto) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class UpdateTechnologyCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<UpdateTechnologyCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(UpdateTechnologyCommand request, CancellationToken cancellationToken)
        {
            var dto = request.Dto;
            var name = dto.Name.Trim();
            var description = (dto.Description ?? string.Empty).Trim();

            // Ładujemy agregat w całości — operacje + ich kolekcje navigacyjne.
            // To pozwala usunąć stare wpisy w jednym `SaveChanges` (children kasują się
            // przez RemoveRange, bo wejścia mają Cascade na FK).
            var technology = await context.Set<Technology>()
                .Include(t => t.Operations).ThenInclude(o => o.WorkStations)
                .Include(t => t.Operations).ThenInclude(o => o.OperationProducts)
                .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);

            if (technology is null)
                return OperationResult<MediatR.Unit>.NotFound($"Technologia #{request.Id} nie istnieje.");

            var nameTaken = await context.Set<Technology>()
                .AnyAsync(t => t.Id != request.Id && t.Name == name, cancellationToken);

            if (nameTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Technologia o nazwie '{name}' już istnieje.");

            var validation = await CreateTechnologyCommandHandler.LoadAndValidateAsync(
                dto.ProductId, dto.Operations, context, cancellationToken);
            if (validation.error is not null)
                return OperationResult<MediatR.Unit>.BadRequest(validation.error);

            var productsMap = validation.productsMap!;
            var operationTypesMap = validation.operationTypesMap!;
            var workStationsMap = validation.workStationsMap!;

            technology.Name = name;
            technology.Description = description;
            technology.Product = productsMap[dto.ProductId];

            // Replace-all strategy — operacje to agregat-child, więc usuwamy stare i tworzymy nowe.
            // Prostsze i niezawodne niż per-pole merge, kosztem utraty PK operacji (akceptowalne,
            // bo na zewnątrz operacji nikt się dziś nie odwołuje).
            context.Set<OperationTechnology>().RemoveRange(technology.Operations);

            var operationsByClientId = new Dictionary<string, OperationTechnology>();
            var operations = new List<OperationTechnology>(dto.Operations.Count);
            foreach (var op in dto.Operations)
            {
                var entity = CreateTechnologyCommandHandler.MapOperation(op, productsMap, operationTypesMap, workStationsMap);
                operations.Add(entity);
                if (!string.IsNullOrWhiteSpace(op.ClientId))
                    operationsByClientId[op.ClientId!] = entity;
            }

            CreateTechnologyCommandHandler.WirePredecessors(dto.Operations, operations, operationsByClientId);
            technology.Operations = operations;

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.Technologies, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, $"Technologia '{name}' została zaktualizowana.");
        }
    }
}
