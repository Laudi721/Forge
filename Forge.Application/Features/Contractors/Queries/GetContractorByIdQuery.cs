using Forge.Common.Dtos.ProductionOrder;

namespace Forge.Application.Features.Contractors.Queries
{
    public sealed record GetContractorByIdQuery(int Id) : IRequest<OperationResult<ContractorDto>>;

    public sealed class GetContractorByIdQueryHandler(ForgeDbContext context)
        : IRequestHandler<GetContractorByIdQuery, OperationResult<ContractorDto>>
    {
        public async Task<OperationResult<ContractorDto>> Handle(GetContractorByIdQuery request, CancellationToken cancellationToken)
        {
            var contractor = await context.Set<Contractor>()
                .Where(c => c.Id == request.Id)
                .Select(c => new ContractorDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Code = c.Code
                })
                .FirstOrDefaultAsync(cancellationToken);

            return contractor is null
                ? OperationResult<ContractorDto>.NotFound($"Kontrahent #{request.Id} nie istnieje.")
                : OperationResult<ContractorDto>.Ok(contractor);
        }
    }
}
