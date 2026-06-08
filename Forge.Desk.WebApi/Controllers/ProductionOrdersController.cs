using Forge.Application.Features.ProductionOrders.Requests;
using Forge.Common.Dtos.ProductionOrder;
using Forge.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;

namespace Forge.Desk.WebApi.Controllers
{
    public class ProductionOrdersController(ISender mediator) : ForgeBaseController
    {

        [HttpGet]
        [Authorize(Policy = ClaimKeys.ProductionOrderRead)]
        public async Task<ActionResult<IReadOnlyList<ProductionOrderDto>>> Get(CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetProductionOrderQuery(), cancellationToken);

            return Ok(result);
        }

        //[HttpGet("{id:int}")]
        //[Authorize(Policy = ClaimKeys.ProductsRead)]
        //public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        //{
        //    var result = await mediator.Send(new GetProductByIdQuery(id), cancellationToken);

        //    return MapToResponse(result);
        //}

        //[HttpPost]
        //[Authorize(Policy = ClaimKeys.ProductsCreate)]
        //public async Task<IActionResult> Create([FromBody] ProductCreateRequest request, CancellationToken cancellationToken)
        //{
        //    var result = await mediator.Send(new CreateProductCommand(request), cancellationToken);

        //    return MapToResponse(result, successStatusCode: StatusCodes.Status201Created);
        //}

        //[HttpPut("{id:int}")]
        //[Authorize(Policy = ClaimKeys.ProductsUpdate)]
        //public async Task<IActionResult> Update(int id, [FromBody] ProductUpdateRequest request, CancellationToken cancellationToken)
        //{
        //    var result = await mediator.Send(new UpdateProductCommand(id, request), cancellationToken);

        //    return MapToResponse(result);
        //}

        //[HttpDelete("{id:int}")]
        //[Authorize(Policy = ClaimKeys.ProductsDelete)]
        //public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        //{
        //    var result = await mediator.Send(new DeleteProductCommand(id), cancellationToken);

        //    return MapToResponse(result);
        //}
    }
}
