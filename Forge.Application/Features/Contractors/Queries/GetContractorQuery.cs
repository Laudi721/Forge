using Forge.Common.Dtos.ProductionOrder;

namespace Forge.Application.Features.Contractors.Queries
{
    public sealed record GetContractorQuery : IRequest<IReadOnlyList<ContractorDto>>;

    public sealed class GetContractorQueryHandler(ForgeDbContext context)
        : IRequestHandler<GetContractorQuery, IReadOnlyList<ContractorDto>>
    {
        public async Task<IReadOnlyList<ContractorDto>> Handle(GetContractorQuery request, CancellationToken cancellationToken)
        {
            return await context.Set<Contractor>()
                .Select(c => new ContractorDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Code = c.Code
                })
                .ToListAsync(cancellationToken);
        }
    }
}
