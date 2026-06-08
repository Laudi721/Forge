using Forge.Common.Dtos;
using Forge.Database;
using Forge.Database.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Users.Queries
{
    public sealed record GetUsersQuery() : IRequest<IReadOnlyList<UserDto>>;

    public sealed class GetUsersQueryHandler(ForgeDbContext context) : IRequestHandler<GetUsersQuery, IReadOnlyList<UserDto>>
    {
        public async Task<IReadOnlyList<UserDto>> Handle(GetUsersQuery request, CancellationToken cancellationToken) => await context.Set<User>()
            .AsNoTracking()
            .OrderBy(u => u.Login)
            .Select(u => new UserDto
            {
                Id = u.Id,
                Login = u.Login,
                Name = u.Name,
                IsArchive = u.IsArchive,
                Roles = u.Roles.Select(r => r.Name).ToList()
            })
            .ToListAsync(cancellationToken);
    }
}
