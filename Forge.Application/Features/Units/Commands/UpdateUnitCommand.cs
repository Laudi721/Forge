using Forge.Application.Features.Units.Requests;
using UnitEntity = Forge.Database.Models.Unit;

namespace Forge.Application.Features.Units.Commands
{
    public sealed record UpdateUnitCommand(int Id, UnitUpdateRequest Dto) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class UpdateUnitCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<UpdateUnitCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(UpdateUnitCommand request, CancellationToken cancellationToken)
        {
            var unit = await context.Set<UnitEntity>()
                .FirstOrDefaultAsync(u => u.Id == request.Id, cancellationToken);

            if (unit is null)
                return OperationResult<MediatR.Unit>.NotFound($"Jednostka #{request.Id} nie istnieje.");

            var name = request.Dto.Name.Trim();
            var code = request.Dto.Code.Trim();

            var codeTaken = await context.Set<UnitEntity>()
                .AnyAsync(u => u.Id != request.Id && u.Code == code, cancellationToken);

            if (codeTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Jednostka o kodzie '{code}' już istnieje.");

            var nameTaken = await context.Set<UnitEntity>()
                .AnyAsync(u => u.Id != request.Id && u.Name == name, cancellationToken);

            if (nameTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Jednostka o nazwie '{name}' już istnieje.");

            unit.Name = name;
            unit.Code = code;

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.Units, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, $"Jednostka '{name}' została zaktualizowana.");
        }
    }
}
