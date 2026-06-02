using Forge.Application.Common;
using Forge.Common.Dtos;
using Forge.Database;
using Forge.Database.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Users.Queries
{
    public sealed record GetUserByIdQuery(int Id) : IRequest<OperationResult<UserDetailsDto>>;

    public sealed class GetUserByIdQueryHandler(ForgeDbContext context) : IRequestHandler<GetUserByIdQuery, OperationResult<UserDetailsDto>>
    {
        public async Task<OperationResult<UserDetailsDto>> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
        {
            var user = await context.Set<User>()
                .AsNoTracking()
                .Where(u => u.Id == request.Id)
                .Select(u => new UserDetailsDto
                {
                    Id = u.Id,
                    Login = u.Login,
                    Name = u.Name,
                    IsArchive = u.IsArchive,
                    RoleIds = u.Roles.Select(r => r.Id).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            return user is null
                ? OperationResult<UserDetailsDto>.NotFound($"Użytkownik #{request.Id} nie istnieje.")
                : OperationResult<UserDetailsDto>.Ok(user);
        }
    }
}
