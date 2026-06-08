using Forge.Application.Features.Products.Commands;
using Forge.Application.Features.Products.Queries;
using Forge.Application.Features.Products.Requests;
using Forge.Common.Dtos;
using Forge.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;

namespace Forge.Desk.WebApi.Controllers
{
    public class ProductsController : ForgeBaseController
    {
        private readonly ISender _mediator;

        public ProductsController(ISender mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Authorize(Policy = ClaimKeys.ProductsRead)]
        public async Task<ActionResult<IReadOnlyList<ProductDto>>> Get(CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetProductQuery(), cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = ClaimKeys.ProductsRead)]
        public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetProductByIdQuery(id), cancellationToken);

            return MapToResponse(result);
        }

        [HttpPost]
        [Authorize(Policy = ClaimKeys.ProductsCreate)]
        public async Task<IActionResult> Create([FromBody] ProductCreateRequest request, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new CreateProductCommand(request), cancellationToken);

            return MapToResponse(result, successStatusCode: StatusCodes.Status201Created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = ClaimKeys.ProductsUpdate)]
        public async Task<IActionResult> Update(int id, [FromBody] ProductUpdateRequest request, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new UpdateProductCommand(id, request), cancellationToken);

            return MapToResponse(result);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = ClaimKeys.ProductsDelete)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new DeleteProductCommand(id), cancellationToken);

            return MapToResponse(result);
        }
    }
}
