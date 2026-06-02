using Forge.Application.Common;
using Forge.Application.Features.Users.Requests;
using Forge.Common.Interfaces;
using Forge.Database;
using Forge.Database.Models;
using Forge.Realtime;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Users.Commands
{
    public sealed record UpdateUserCommand(int Id, UserUpdateRequest Dto) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class UpdateUserCommandHandler(ForgeDbContext context,
        IPasswordService passwordService,
        IRealtimeNotifier notifier) : IRequestHandler<UpdateUserCommand, OperationResult<MediatR.   Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
        {
            var user = await context.Set<User>()
                .Include(u => u.Roles)
                .FirstOrDefaultAsync(u => u.Id == request.Id, cancellationToken);

            if (user is null)
                return OperationResult<MediatR.Unit>.NotFound($"Użytkownik #{request.Id} nie istnieje.");

            var dto = request.Dto;
            var login = dto.Login.Trim();

            var loginTaken = await context.Set<User>()
                .AnyAsync(u => u.Id != request.Id && u.Login == login, cancellationToken);

            if (loginTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Login '{login}' jest już zajęty.");

            var roles = dto.RoleIds.Count == 0
                ? new List<Role>()
                : await context.Set<Role>()
                    .Where(r => dto.RoleIds.Contains(r.Id))
                    .ToListAsync(cancellationToken);

            if (roles.Count != dto.RoleIds.Count)
                return OperationResult<MediatR.Unit>.BadRequest("Jedna lub więcej wskazanych ról nie istnieje.");

            user.Login = login;
            user.Name = dto.Name.Trim();

            // Hasło zostawiamy bez zmian, jeśli użytkownik nie podał nowego.
            if (!string.IsNullOrEmpty(dto.Password))
                user.PasswordHash = passwordService.Hash(dto.Password);

            user.Roles = roles;

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.Users, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, $"Użytkownik '{user.Login}' został zaktualizowany.");
        }
    }
}
