using Forge.Common.Dtos;
using Forge.Common.Dtos.Technology;

namespace Forge.Application.Features.Technologies.Queries
{
    public sealed record GetTechnologyByIdQuery(int Id) : IRequest<OperationResult<TechnologyDto>>;

    public sealed class GetTechnologyByIdQueryHandler(ForgeDbContext context)
        : IRequestHandler<GetTechnologyByIdQuery, OperationResult<TechnologyDto>>
    {
        public async Task<OperationResult<TechnologyDto>> Handle(GetTechnologyByIdQuery request, CancellationToken cancellationToken)
        {
            var technology = await context.Set<Technology>()
                .Where(t => t.Id == request.Id)
                .Select(t => new TechnologyDto
                {
                    Id = t.Id,
                    Name = t.Name,
                    Description = t.Description,
                    ProductId = t.ProductId,
                    Product = new ProductDto
                    {
                        Id = t.Product.Id,
                        Name = t.Product.Name,
                        Code = t.Product.Code,
                        Unit = new UnitDto
                        {
                            Id = t.Product.Unit.Id,
                            Name = t.Product.Unit.Name,
                            Code = t.Product.Unit.Code
                        }
                    },
                    Operations = t.Operations.Select(o => new OperationTechnologyDto
                    {
                        Id = o.Id,
                        Name = o.Name,
                        Description = o.Description,
                        ProductionRate = o.ProductionRate,
                        PlannedUnitTimeSeconds = o.PlannedUnitTimeSeconds,
                        OutputProductId = o.OperationProducts.Where(i => i.IsOutputProduct).Select(i => (int?)i.ProductId).FirstOrDefault(),
                        OutputQuantity = o.OperationProducts.Where(i => i.IsOutputProduct).Select(i => (decimal?)i.Quantity).FirstOrDefault(),
                        OutputProduct = o.OperationProducts.Where(i => i.IsOutputProduct).Select(i => new ProductDto
                        {
                            Id = i.Product.Id,
                            Name = i.Product.Name,
                            Code = i.Product.Code,
                            Unit = new UnitDto
                            {
                                Id = i.Product.Unit.Id,
                                Name = i.Product.Unit.Name,
                                Code = i.Product.Unit.Code
                            }
                        }).FirstOrDefault(),
                        OperationType = new OperationTypeDto
                        {
                            Id = o.OperationType.Id,
                            Name = o.OperationType.Name
                        },
                        WorkStations = o.WorkStations.Select(w => new WorkStationDto
                        {
                            Id = w.Id,
                            Name = w.Name,
                            Code = w.Code,
                            IsArchive = w.IsArchive
                        }).ToList(),
                        Inputs = o.OperationProducts.Where(i => !i.IsOutputProduct).Select(i => new OperationTechnologyProductDto
                        {
                            ProductId = i.ProductId,
                            Quantity = i.Quantity,
                            Product = new ProductDto
                            {
                                Id = i.Product.Id,
                                Name = i.Product.Name,
                                Code = i.Product.Code,
                                Unit = new UnitDto
                                {
                                    Id = i.Product.Unit.Id,
                                    Name = i.Product.Unit.Name,
                                    Code = i.Product.Unit.Code
                                }
                            }
                        }).ToList(),
                        PreviousOperationIds = o.PreviousOperations.Select(p => p.Id).ToList()
                    }).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            return technology is null
                ? OperationResult<TechnologyDto>.NotFound($"Technologia #{request.Id} nie istnieje.")
                : OperationResult<TechnologyDto>.Ok(technology);
        }
    }
}
