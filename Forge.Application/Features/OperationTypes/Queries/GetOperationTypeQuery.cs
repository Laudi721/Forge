using Forge.Application.Features.OperationTypes.Queries;
using Forge.Common.Dtos;

namespace Forge.Application.Features.OperationTypes.Queries
{
    public sealed record GetOperationTypeQuery() : IRequest<IReadOnlyList<OperationTypeDto>>;

    public sealed class GetOperationTypeQueryHandler(ForgeDbContext context) : IRequestHandler<GetOperationTypeQuery, IReadOnlyList<OperationTypeDto>>
    {
        public async Task<IReadOnlyList<OperationTypeDto>> Handle(GetOperationTypeQuery request, CancellationToken cancellationToken)
        {
            return await context.Set<OperationType>()
                .Select(a => new OperationTypeDto
                {
                    Id = a.Id,
                    Name = a.Name,
                })
                .ToListAsync(cancellationToken);
        }
    }
}

