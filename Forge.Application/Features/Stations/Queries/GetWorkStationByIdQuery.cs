using Forge.Application.Common;
using Forge.Common.Dtos;
using Forge.Database;
using Forge.Database.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Stations.Queries
{
    public sealed record GetWorkStationByIdQuery(int Id) : IRequest<OperationResult<WorkStationDto>>;

    public sealed class GetWorkStationByIdQueryHandler(ForgeDbContext context)
        : IRequestHandler<GetWorkStationByIdQuery, OperationResult<WorkStationDto>>
    {
        public async Task<OperationResult<WorkStationDto>> Handle(GetWorkStationByIdQuery request, CancellationToken cancellationToken)
        {
            var workStation = await context.Set<WorkStation>()
                .Where(ws => ws.Id == request.Id)
                .Select(ws => new WorkStationDto
                {
                    Id = ws.Id,
                    Name = ws.Name,
                    Code = ws.Code,
                    IsArchive = ws.IsArchive,
                    OperationTypes = ws.OperationTypes.Select(ot => new OperationTypeDto
                    {
                        Id = ot.Id,
                        Name = ot.Name,
                    }).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            return workStation is null
                ? OperationResult<WorkStationDto>.NotFound($"Stanowisko #{request.Id} nie istnieje.")
                : OperationResult<WorkStationDto>.Ok(workStation);
        }
    }
}
