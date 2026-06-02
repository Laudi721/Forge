using Forge.Application.Features.OperationTypes.Commands;
using Forge.Application.Features.OperationTypes.Queries;
using Forge.Application.Features.OperationTypes.Requests;
using Forge.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;

namespace Forge.Desk.WebApi.Controllers
{
    public class OperationTypesController : ForgeBaseController
    {
        private readonly ISender _mediator;

        public OperationTypesController(ISender mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Authorize(Policy = ClaimKeys.OperationTypesRead)]
        public async Task<ActionResult<IReadOnlyList<OperationTypeDto>>> Get(CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetOperationTypeQuery(), cancellationToken);

            return Ok(result);
        }

        [HttpPost]
        [Authorize(Policy = ClaimKeys.OperationTypesCreate)]
        public async Task<IActionResult> Create([FromBody] CreateOperationTypeRequest request, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new CreateOperationTypeCommand(request), cancellationToken);

            return MapToResponse(result, successStatusCode: StatusCodes.Status201Created);
        }
    }
}
