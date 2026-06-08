using Forge.Common.Dtos;
using Forge.Database;
using Forge.Database.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Roles.Queries
{
    public sealed record GetRolesQuery() : IRequest<IReadOnlyList<RoleDto>>;
    public sealed class GetRolesQueryHandler(ForgeDbContext context) : IRequestHandler<GetRolesQuery, IReadOnlyList<RoleDto>>
    {
        public async Task<IReadOnlyList<RoleDto>> Handle(GetRolesQuery request, CancellationToken cancellationToken)
        {
            return await context.Set<Role>()
                .Include(a => a.Users)
                .Include(a => a.Claims)
                .AsNoTracking()
                .Select(a => new RoleDto
                {
                    Id = a.Id,
                    Name = a.Name,
                    UsersCount = a.Users.Count,
                    IsArchive = a.IsArchive,
                    Claims = a.Claims.Select(c => c.Key).ToList(),
                    CanBeDeleted = a.Users.Any() || a.Name == "Admin"
                }).ToListAsync();

            //var result = roles.Select(a => new RoleDto
            //{
            //    Id = a.Id,
            //    Name = a.Name,
            //    UsersCount = a.Users.Count,
            //    IsArchive = a.IsArchive,
            //    Claims = a.Claims.Select(c => c.Key).ToList(),
            //    CanBeDeleted = a.Users.Any() || a.Name == "Admin"
            //}).ToList();

            //return result;
        }

    }
}
