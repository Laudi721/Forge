using Forge.Application.Common;
using Forge.Application.Features.Stations.Requests;
using Forge.Database;
using Forge.Database.Models;
using Forge.Realtime;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Stations.Commands
{
    public sealed record CreateWorkStationCommand(WorkStationCreateRequest Dto) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class CreateWorkStationCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<CreateWorkStationCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(CreateWorkStationCommand request, CancellationToken cancellationToken)
        {
            var dto = request.Dto;
            var code = dto.Code.Trim();
            var name = dto.Name.Trim();

            var codeTaken = await context.Set<WorkStation>()
                .AnyAsync(w => w.Code == code, cancellationToken);

            if (codeTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Stanowisko o kodzie '{code}' już istnieje.");

            var operationTypes = dto.OperationTypeIds.Count == 0
                ? new List<OperationType>()
                : await context.Set<OperationType>()
                    .Where(x => dto.OperationTypeIds.Contains(x.Id))
                    .ToListAsync(cancellationToken);

            if (operationTypes.Count != dto.OperationTypeIds.Count)
                return OperationResult<MediatR.Unit>.BadRequest("Jeden lub więcej wskazanych typów operacji nie istnieje.");

            context.Set<WorkStation>().Add(new WorkStation
            {
                Name = name,
                Code = code,
                OperationTypes = operationTypes
            });

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.WorkStations, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, $"Stanowisko '{name}' zostało utworzone.");
        }
    }
}
