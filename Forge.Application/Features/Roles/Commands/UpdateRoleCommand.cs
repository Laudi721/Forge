using Forge.Application.Common;
using Forge.Application.Features.Roles.Requests;
using Forge.Database;
using Forge.Database.Models;
using Forge.Realtime;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Roles.Commands
{
    public sealed record UpdateRoleCommand(int Id, RoleUpdateRequest Dto) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class UpdateRoleCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<UpdateRoleCommand, OperationResult<MediatR.Unit>>
    {

        public async Task<OperationResult<MediatR.Unit>> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
        {
            var role = await context.Set<Role>()
                .Include(r => r.Claims)
                .FirstAsync(r => r.Id == request.Id, cancellationToken);

            var name = request.Dto.Name;

            // Sprawdzenie unikalności — pomijając samego siebie.
            var nameTaken = await context.Set<Role>()
                .AnyAsync(r => r.Id != request.Id && r.Name == name, cancellationToken);

            if (nameTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Rola '{name}' już istnieje.");

            role.Name = name;

            // Pełna podmiana zestawu — front zawsze wysyła kompletną listę kluczy.
            var keys = request.Dto.Claims.Distinct().ToList();
            var newClaims = await context.Set<Claim>()
                .Where(c => keys.Contains(c.Key))
                .ToListAsync(cancellationToken);

            role.Claims.Clear();
            role.Claims.AddRange(newClaims);

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.Roles, cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, "Rola została zaktualizowana.");
        }
    }
}
