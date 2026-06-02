using Forge.Application.Features.Units.Commands;
using Forge.Application.Features.Units.Queries;
using Forge.Application.Features.Units.Requests;
using Forge.Common.Dtos;
using Forge.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;

namespace Forge.Desk.WebApi.Controllers
{
    public class UnitsController : ForgeBaseController
    {
        private readonly ISender _mediator;

        public UnitsController(ISender mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Authorize(Policy = ClaimKeys.UnitsRead)]
        public async Task<ActionResult<IReadOnlyList<UnitDto>>> Get(CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetUnitQuery(), cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = ClaimKeys.UnitsRead)]
        public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetUnitByIdQuery(id), cancellationToken);

            return MapToResponse(result);
        }

        [HttpPost]
        [Authorize(Policy = ClaimKeys.UnitsCreate)]
        public async Task<IActionResult> Create([FromBody] UnitCreateRequest request, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new CreateUnitCommand(request), cancellationToken);

            return MapToResponse(result, successStatusCode: StatusCodes.Status201Created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = ClaimKeys.UnitsUpdate)]
        public async Task<IActionResult> Update(int id, [FromBody] UnitUpdateRequest request, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new UpdateUnitCommand(id, request), cancellationToken);

            return MapToResponse(result);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = ClaimKeys.UnitsDelete)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new DeleteUnitCommand(id), cancellationToken);

            return MapToResponse(result);
        }
    }
}
