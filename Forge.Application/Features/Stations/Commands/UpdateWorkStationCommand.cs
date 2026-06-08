using Forge.Application.Common;
using Forge.Application.Features.Stations.Requests;
using Forge.Database;
using Forge.Database.Models;
using Forge.Realtime;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Stations.Commands
{
    public sealed record UpdateWorkStationCommand(int Id, WorkStationUpdateRequest Dto) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class UpdateWorkStationCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<UpdateWorkStationCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(UpdateWorkStationCommand request, CancellationToken cancellationToken)
        {
            var workStation = await context.Set<WorkStation>()
                .Include(w => w.OperationTypes)
                .FirstOrDefaultAsync(w => w.Id == request.Id, cancellationToken);

            if (workStation is null)
                return OperationResult<MediatR.Unit>.NotFound($"Stanowisko #{request.Id} nie istnieje.");

            var dto = request.Dto;
            var code = dto.Code.Trim();
            var name = dto.Name.Trim();

            var codeTaken = await context.Set<WorkStation>()
                .AnyAsync(w => w.Id != request.Id && w.Code == code, cancellationToken);

            if (codeTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Stanowisko o kodzie '{code}' już istnieje.");

            var operationTypes = dto.OperationTypeIds.Count == 0
                ? new List<OperationType>()
                : await context.Set<OperationType>()
                    .Where(x => dto.OperationTypeIds.Contains(x.Id))
                    .ToListAsync(cancellationToken);

            if (operationTypes.Count != dto.OperationTypeIds.Count)
                return OperationResult<MediatR.Unit>.BadRequest("Jeden lub więcej wskazanych typów operacji nie istnieje.");

            workStation.Code = code;
            workStation.Name = name;
            workStation.OperationTypes = operationTypes;

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.WorkStations, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, $"Stanowisko '{name}' zostało zaktualizowane.");
        }
    }
}
