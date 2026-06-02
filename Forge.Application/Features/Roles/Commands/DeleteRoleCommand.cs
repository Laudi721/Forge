using System;
using System.Collections.Generic;
using System.Text;
using Forge.Application.Common;
using Forge.Database;
using Forge.Database.Models;
using Forge.Realtime;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query.Internal;

namespace Forge.Application.Features.Roles.Commands
{
    public sealed record DeleteRoleCommand(int roleId) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class DeleteRoleCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<DeleteRoleCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
        {
            var role = await context.Set<Role>()
                .Include(a => a.Users)
                .FirstAsync(a => a.Id == request.roleId);

            if(role.Users.Any())
                return OperationResult<MediatR.Unit>.BadRequest("Nie można usunąć roli, która jest przypisana do użytkowników");

            context.Remove(role);
            await context.SaveChangesAsync();

            await notifier.EntityChangedAsync(RealtimeEntities.Roles, cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, "Rola została usunięta");
        }
    }
}
