using System;
using System.Collections.Generic;
using System.Text;
using Forge.Application.Common;
using Forge.Database;
using Forge.Database.Models;
using Forge.Realtime;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Roles.Commands
{
    public sealed record ToggleRoleArchiveCommand(int id) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class ToggleRoleArchiveCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<ToggleRoleArchiveCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(ToggleRoleArchiveCommand request, CancellationToken cancellationToken)
        {
            var role = await context.Set<Role>()
                .Include(a => a.Users)
                .FirstAsync(a => a.Id == request.id);

            role.IsArchive = !role.IsArchive;

            await context.SaveChangesAsync();
            await notifier.EntityChangedAsync(RealtimeEntities.Roles, cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, "Rola została zarchiwizowana");
        }
    }
}
