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
    public sealed record CreateUserCommand(UserCreateRequest Dto) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class CreateUserCommandHandler(ForgeDbContext context,
        IPasswordService passwordService,
        IRealtimeNotifier notifier) : IRequestHandler<CreateUserCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(CreateUserCommand request, CancellationToken cancellationToken)
        {
            var dto = request.Dto;

            var loginTaken = await context.Set<User>().AnyAsync(u => u.Login == dto.Login, cancellationToken);
            
            if (loginTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Login '{dto.Login}' jest już zajęty.");

            var roles = await context.Set<Role>()
                .Where(r => dto.RoleIds.Contains(r.Id))
                .ToListAsync(cancellationToken);

            var user = new User
            {
                Login = dto.Login,
                Name = dto.Name,
                PasswordHash = passwordService.Hash(dto.Password),
                IsArchive = false,
                Roles = roles
            };

            context.Set<User>().Add(user);
            await context.SaveChangesAsync(cancellationToken);

            await notifier.EntityChangedAsync(RealtimeEntities.Users, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, $"Użytkownik '{user.Login}' został utworzony.");
        }
    }
}
