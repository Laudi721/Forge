using Forge.Application.Common;
using Forge.Common.Dtos;
using Forge.Database;
using Forge.Database.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Auth.Queries
{
    public sealed record GetCurrentUserQuery(int UserId) : IRequest<OperationResult<CurrentUserDto>>;

    public sealed class GetCurrentUserQueryHandler : IRequestHandler<GetCurrentUserQuery, OperationResult<CurrentUserDto>>
    {
        private readonly ForgeDbContext _context;

        public GetCurrentUserQueryHandler(ForgeDbContext context)
        {
            _context = context;
        }

        public async Task<OperationResult<CurrentUserDto>> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
        {
            var user = await _context.Set<User>()
                .AsNoTracking()
                .Where(u => u.Id == request.UserId && !u.IsArchive)
                .Select(u => new
                {
                    u.Id,
                    u.Login,
                    u.Name,
                    Claims = u.Roles.Where(r => !r.IsArchive).SelectMany(r => r.Claims).Select(c => c.Key).Distinct().ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (user is null)
                return OperationResult<CurrentUserDto>.NotFound("Użytkownik nie istnieje.");

            return OperationResult<CurrentUserDto>.Ok(new CurrentUserDto
            {
                UserId = user.Id,
                Login = user.Login,
                Name = user.Name,
                Claims = user.Claims
            });
        }
    }
}
