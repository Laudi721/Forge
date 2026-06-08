using Forge.Common.Dtos;
using UnitEntity = Forge.Database.Models.Unit;

namespace Forge.Application.Features.Units.Queries
{
    public sealed record GetUnitByIdQuery(int Id) : IRequest<OperationResult<UnitDto>>;

    public sealed class GetUnitByIdQueryHandler(ForgeDbContext context)
        : IRequestHandler<GetUnitByIdQuery, OperationResult<UnitDto>>
    {
        public async Task<OperationResult<UnitDto>> Handle(GetUnitByIdQuery request, CancellationToken cancellationToken)
        {
            var unit = await context.Set<UnitEntity>()
                .Where(a => a.Id == request.Id)
                .Select(a => new UnitDto
                {
                    Id = a.Id,
                    Name = a.Name,
                    Code = a.Code
                })
                .FirstOrDefaultAsync(cancellationToken);

            return unit is not null
                ? OperationResult<UnitDto>.Ok(unit)
                : OperationResult<UnitDto>.NotFound($"Jednostka #{request.Id} nie istnieje.");
        }
    }
}
