using Forge.Application.Features.Stations.Commands;
using Forge.Application.Features.Stations.Queries;
using Forge.Application.Features.Stations.Requests;
using Forge.Common.Dtos;
using Forge.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;

namespace Forge.Desk.WebApi.Controllers
{
    public class WorkStationsController : ForgeBaseController
    {
        private readonly ISender _mediator;

        public WorkStationsController(ISender mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Authorize(Policy = ClaimKeys.WorkStationsRead)]
        public async Task<ActionResult<IReadOnlyList<WorkStationDto>>> Get(CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetWorkStationQuery(), cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = ClaimKeys.WorkStationsRead)]
        public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetWorkStationByIdQuery(id), cancellationToken);

            return MapToResponse(result);
        }

        [HttpPost]
        [Authorize(Policy = ClaimKeys.WorkStationsCreate)]
        public async Task<IActionResult> Create([FromBody] WorkStationCreateRequest request, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new CreateWorkStationCommand(request), cancellationToken);

            return MapToResponse(result, successStatusCode: StatusCodes.Status201Created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = ClaimKeys.WorkStationsUpdate)]
        public async Task<IActionResult> Update(int id, [FromBody] WorkStationUpdateRequest request, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new UpdateWorkStationCommand(id, request), cancellationToken);

            return MapToResponse(result);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = ClaimKeys.WorkStationsDelete)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new DeleteWorkStationCommand(id), cancellationToken);

            return MapToResponse(result);
        }

        [HttpPost("archive/{id:int}")]
        [Authorize(Policy = ClaimKeys.WorkStationsArchive)]
        public async Task<IActionResult> ToggleArchive(int id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new ToggleArchiveWorkStationCommand(id), cancellationToken);

            return MapToResponse(result);
        }
    }
}
