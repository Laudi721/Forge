using System;
using System.Collections.Generic;
using System.Text;
using Forge.Common.Dtos.ProductionOrder;

namespace Forge.Application.Features.ProductionOrders.Requests
{
    public sealed record GetProductionOrderQuery() : IRequest<IReadOnlyList<ProductionOrderDto>>;

    public sealed class GetProductionOrderQueryHandler(ForgeDbContext context) : IRequestHandler<GetProductionOrderQuery, IReadOnlyList<ProductionOrderDto>>
    {
        public async Task<IReadOnlyList<ProductionOrderDto>> Handle(GetProductionOrderQuery request, CancellationToken cancellationToken)
        {
            return null;
        }
    }
}
