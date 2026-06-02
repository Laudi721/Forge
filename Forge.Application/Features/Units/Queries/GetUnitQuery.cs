using System;
using System.Collections.Generic;
using System.Text;
using Forge.Common.Dtos;
using Unit = Forge.Database.Models.Unit;

namespace Forge.Application.Features.Units.Queries
{
    public sealed record GetUnitQuery : IRequest<IReadOnlyList<UnitDto>>;

    public sealed class GetUnitQueryHandler(ForgeDbContext context) : IRequestHandler<GetUnitQuery, IReadOnlyList<UnitDto>>
    {
        public async Task<IReadOnlyList<UnitDto>> Handle(GetUnitQuery request, CancellationToken cancellationToken)
        {
            return await context.Set<Unit>()
                .Select(u => new UnitDto
                {
                    Id = u.Id,
                    Name = u.Name,
                    Code = u.Code
                })
                .ToListAsync(cancellationToken);
        }
    }
}
