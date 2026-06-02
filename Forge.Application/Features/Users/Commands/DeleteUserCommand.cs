using Forge.Application.Common;
using Forge.Common.Interfaces;
using Forge.Database;
using Forge.Database.Models;
using Forge.Realtime;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Users.Commands
{
    public sealed record DeleteUserCommand(int UserId, int CurrentUserId) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class DeleteUserCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<DeleteUserCommand, OperationResult<MediatR.Unit>>
    {

        public async Task<OperationResult<MediatR.Unit>> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
        {
            if (request.UserId == request.CurrentUserId)
                return OperationResult<MediatR.Unit>.BadRequest("Nie można usunąć własnego konta.");

            var user = await context.Set<User>()
                .Include(u => u.Roles)
                .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

            if (user == null)
                return OperationResult<MediatR.Unit>.NotFound();

            context.Set<User>().Remove(user);
            await context.SaveChangesAsync(cancellationToken);

            await notifier.EntityChangedAsync(RealtimeEntities.Users, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value);
        }
    }
}
