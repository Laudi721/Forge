using Forge.Common.Dtos;

namespace Forge.Application.Features.Products.Queries
{
    public sealed record GetProductQuery : IRequest<IReadOnlyList<ProductDto>>;

    public sealed class GetProductQueryHandler(ForgeDbContext context)
        : IRequestHandler<GetProductQuery, IReadOnlyList<ProductDto>>
    {
        public async Task<IReadOnlyList<ProductDto>> Handle(GetProductQuery request, CancellationToken cancellationToken)
        {
            return await context.Set<Product>()
                .Include(a => a.Unit)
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
                .ToListAsync(cancellationToken);
        }
    }
}
