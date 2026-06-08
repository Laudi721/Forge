using Forge.Application.Common;
using Forge.Common.Dtos;
using Forge.Database;
using Forge.Database.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Roles.Queries
{
    public sealed record GetRoleByIdQuery(int Id) : IRequest<OperationResult<RoleDto>>;

    public sealed class GetRoleByIdQueryHandler(ForgeDbContext context) : IRequestHandler<GetRoleByIdQuery, OperationResult<RoleDto>>
    {
        public async Task<OperationResult<RoleDto>> Handle(GetRoleByIdQuery request, CancellationToken cancellationToken)
        {
            var role = await context.Set<Role>()
                .AsNoTracking()
                .Where(r => r.Id == request.Id)
                .Select(r => new RoleDto
                {
                    Id = r.Id,
                    Name = r.Name,
                    UsersCount = r.Users.Count,
                    IsArchive = r.IsArchive,
                    Claims = r.Claims.Select(c => c.Key).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            return role is null
                ? OperationResult<RoleDto>.NotFound($"Rola #{request.Id} nie istnieje.")
                : OperationResult<RoleDto>.Ok(role);
        }
    }
}
