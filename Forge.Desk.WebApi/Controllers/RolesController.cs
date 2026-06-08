using Forge.Application.Features.Roles.Commands;
using Forge.Application.Features.Roles.Queries;
using Forge.Application.Features.Roles.Requests;
using Forge.Common.Dtos;
using Forge.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;

namespace Forge.Desk.WebApi.Controllers
{
    public class RolesController : ForgeBaseController
    {
        private readonly ISender _mediator;

        public RolesController(ISender mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Authorize(Policy = ClaimKeys.RolesRead)]
        public async Task<ActionResult<IReadOnlyList<RoleDto>>> Get(CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetRolesQuery(), cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = ClaimKeys.RolesRead)]
        public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetRoleByIdQuery(id), cancellationToken);

            return MapToResponse(result);
        }

        [HttpPost]
        [Authorize(Policy = ClaimKeys.RolesCreate)]
        public async Task<IActionResult> Create([FromBody] RoleCreateRequest dto, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new CreateRoleCommand(dto), cancellationToken);

            return MapToResponse(result, successStatusCode: StatusCodes.Status201Created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = ClaimKeys.RolesUpdate)]
        public async Task<IActionResult> Update(int id, [FromBody] RoleUpdateRequest dto, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new UpdateRoleCommand(id, dto), cancellationToken);

            return MapToResponse(result);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = ClaimKeys.RolesDelete)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new DeleteRoleCommand(id), cancellationToken);

            return MapToResponse(result, successStatusCode: StatusCodes.Status201Created);
        }

        [HttpPost("archive/{id:int}")]
        [Authorize(Policy = ClaimKeys.RolesArchive)]
        public async Task<IActionResult> ToggleArchive(int id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new ToggleRoleArchiveCommand(id), cancellationToken);

            return MapToResponse(result);
        }
    }
}
