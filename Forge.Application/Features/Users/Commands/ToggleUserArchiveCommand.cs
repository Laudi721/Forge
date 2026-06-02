using Forge.Application.Common;
using Forge.Common.Interfaces;
using Forge.Database;
using Forge.Realtime;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Users.Commands
{
    public sealed record ToggleUserArchiveCommand(int UserId, int CurrentUserId) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class ToggleUserArchiveCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) :IRequestHandler<ToggleUserArchiveCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(ToggleUserArchiveCommand request, CancellationToken cancellationToken)
        {
            var user = await context.Set<User>()
                .FirstAsync(u => u.Id == request.UserId, cancellationToken);

            user.IsArchive = !user.IsArchive;

            await context.SaveChangesAsync(cancellationToken);

            await notifier.EntityChangedAsync(RealtimeEntities.Users, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value);
        }
    }
}
