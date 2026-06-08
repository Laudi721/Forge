using Forge.Application.Common;
using Forge.Application.Features.Roles.Requests;
using Forge.Database;
using Forge.Database.Models;
using Forge.Realtime;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Roles.Commands
{
    public sealed record CreateRoleCommand(RoleCreateRequest Dto) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class CreateRoleCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<CreateRoleCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
        {
            var name = request.Dto.Name.Trim();

            var nameTaken = await context.Set<Role>()
                .AnyAsync(r => r.Name == name, cancellationToken);

            if (nameTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Rola '{name}' już istnieje.");

            var keys = request.Dto.Claims.Distinct().ToList();
            var claims = await context.Set<Claim>()
                .Where(c => keys.Contains(c.Key))
                .ToListAsync(cancellationToken);

            var role = new Role
            {
                Name = name,
                Claims = claims
            };

            context.Set<Role>().Add(role);
            await context.SaveChangesAsync(cancellationToken);

            await notifier.EntityChangedAsync(RealtimeEntities.Roles, cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, "Rola została utworzona pomyślnie.");
        }
    }
}
