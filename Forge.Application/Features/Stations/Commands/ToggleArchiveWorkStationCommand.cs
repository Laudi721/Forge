using Forge.Application.Common;
using Forge.Database;
using Forge.Database.Models;
using Forge.Realtime;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Stations.Commands
{
    public sealed record ToggleArchiveWorkStationCommand(int Id) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class ToggleArchiveWorkStationCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<ToggleArchiveWorkStationCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(ToggleArchiveWorkStationCommand request, CancellationToken cancellationToken)
        {
            var workStation = await context.Set<WorkStation>()
                .FirstOrDefaultAsync(w => w.Id == request.Id, cancellationToken);

            if (workStation is null)
                return OperationResult<MediatR.Unit>.NotFound($"Stanowisko #{request.Id} nie istnieje.");

            workStation.IsArchive = !workStation.IsArchive;

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.WorkStations, cancellationToken: cancellationToken);

            var msg = workStation.IsArchive
                ? $"Stanowisko '{workStation.Name}' zostało zarchiwizowane."
                : $"Stanowisko '{workStation.Name}' zostało przywrócone.";

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, msg);
        }
    }
}
