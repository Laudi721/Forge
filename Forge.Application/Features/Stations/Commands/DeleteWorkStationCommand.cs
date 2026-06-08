using Forge.Application.Common;
using Forge.Database;
using Forge.Database.Models;
using Forge.Realtime;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Stations.Commands
{
    public sealed record DeleteWorkStationCommand(int Id) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class DeleteWorkStationCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<DeleteWorkStationCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(DeleteWorkStationCommand request, CancellationToken cancellationToken)
        {
            var workStation = await context.Set<WorkStation>()
                .FirstOrDefaultAsync(w => w.Id == request.Id, cancellationToken);

            if (workStation is null)
                return OperationResult<MediatR.Unit>.NotFound($"Stanowisko #{request.Id} nie istnieje.");

            context.Set<WorkStation>().Remove(workStation);

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.WorkStations, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, $"Stanowisko '{workStation.Name}' zostało usunięte.");
        }
    }
}
