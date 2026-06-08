using Forge.Common.Dtos;

namespace Forge.Application.Features.Products.Queries
{
    public sealed record GetProductByIdQuery(int Id) : IRequest<OperationResult<ProductDto>>;

    public sealed class GetProductByIdQueryHandler(ForgeDbContext context)
        : IRequestHandler<GetProductByIdQuery, OperationResult<ProductDto>>
    {
        public async Task<OperationResult<ProductDto>> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
        {
            var product = await context.Set<Product>()
                .Where(p => p.Id == request.Id)
                .Select(p => new ProductDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Code = p.Code,
                    Unit = new UnitDto
                    {
                        Id = p.Unit.Id,
                        Name = p.Unit.Name,
                        Code = p.Unit.Code
                    }
                })
                .FirstOrDefaultAsync(cancellationToken);

            return product is null
                ? OperationResult<ProductDto>.NotFound($"Produkt #{request.Id} nie istnieje.")
                : OperationResult<ProductDto>.Ok(product);
        }
    }
}
