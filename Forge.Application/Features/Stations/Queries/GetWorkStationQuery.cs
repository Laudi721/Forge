using Forge.Common.Dtos;
using Forge.Database;
using Forge.Database.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Stations.Queries
{
    public sealed record GetWorkStationQuery : IRequest<IReadOnlyList<WorkStationDto>>;

    public sealed class GetWorkStationQueryHandler(ForgeDbContext context)
        : IRequestHandler<GetWorkStationQuery, IReadOnlyList<WorkStationDto>>
    {
        public async Task<IReadOnlyList<WorkStationDto>> Handle(GetWorkStationQuery request, CancellationToken cancellationToken)
        {
            return await context.Set<WorkStation>()
                .Select(ws => new WorkStationDto
                {
                    Id = ws.Id,
                    Name = ws.Name,
                    Code = ws.Code,
                    IsArchive = ws.IsArchive,
                    OperationTypes = ws.OperationTypes.Select(o => new OperationTypeDto
                    {
                        Id = o.Id,
                        Name = o.Name,
                    }).ToList()
                })
                .ToListAsync(cancellationToken);
        }
    }
}
