using Forge.Application.Features.Units.Requests;
using UnitEntity = Forge.Database.Models.Unit;

namespace Forge.Application.Features.Units.Commands
{
    public sealed record CreateUnitCommand(UnitCreateRequest Dto) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class CreateUnitCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<CreateUnitCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(CreateUnitCommand request, CancellationToken cancellationToken)
        {
            var name = request.Dto.Name.Trim();
            var code = request.Dto.Code.Trim();

            var codeTaken = await context.Set<UnitEntity>()
                .AnyAsync(u => u.Code == code, cancellationToken);

            if (codeTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Jednostka o kodzie '{code}' już istnieje.");

            var nameTaken = await context.Set<UnitEntity>()
                .AnyAsync(u => u.Name == name, cancellationToken);

            if (nameTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Jednostka o nazwie '{name}' już istnieje.");

            context.Set<UnitEntity>().Add(new UnitEntity
            {
                Name = name,
                Code = code
            });

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.Units, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, $"Jednostka '{name}' została utworzona.");
        }
    }
}
