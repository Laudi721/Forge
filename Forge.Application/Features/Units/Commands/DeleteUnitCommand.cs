using UnitEntity = Forge.Database.Models.Unit;

namespace Forge.Application.Features.Units.Commands
{
    public sealed record DeleteUnitCommand(int Id) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class DeleteUnitCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<DeleteUnitCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(DeleteUnitCommand request, CancellationToken cancellationToken)
        {
            var unit = await context.Set<UnitEntity>()
                .FirstOrDefaultAsync(u => u.Id == request.Id, cancellationToken);

            if (unit is null)
                return OperationResult<MediatR.Unit>.NotFound($"Jednostka #{request.Id} nie istnieje.");

            var isUsed = await context.Set<Product>()
                .AnyAsync(p => p.UnitId == request.Id, cancellationToken);

            if (isUsed)
                return OperationResult<MediatR.Unit>.BadRequest("Nie można usunąć jednostki przypisanej do produktów.");

            context.Set<UnitEntity>().Remove(unit);

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.Units, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, $"Jednostka '{unit.Name}' została usunięta.");
        }
    }
}
