using Forge.Application.Features.Users.Commands;
using Forge.Application.Features.Users.Queries;
using Forge.Application.Features.Users.Requests;
using Forge.Common.Dtos;
using Forge.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Forge.Desk.WebApi.Controllers
{
    public class UsersController : ForgeBaseController
    {
        private readonly ISender _mediator;

        public UsersController(ISender mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Authorize(Policy = ClaimKeys.UsersRead)]
        public async Task<ActionResult<IReadOnlyList<UserDto>>> Get(CancellationToken cancellationToken)
        {
            var users = await _mediator.Send(new GetUsersQuery(), cancellationToken);

            return Ok(users);
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = ClaimKeys.UsersRead)]
        public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetUserByIdQuery(id), cancellationToken);

            return MapToResponse(result);
        }

        [HttpPost]
        [Authorize(Policy = ClaimKeys.UsersCreate)]
        public async Task<IActionResult> Create([FromBody] UserCreateRequest dto, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new CreateUserCommand(dto), cancellationToken);

            return MapToResponse(result, successStatusCode: StatusCodes.Status201Created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = ClaimKeys.UsersUpdate)]
        public async Task<IActionResult> Update(int id, [FromBody] UserUpdateRequest dto, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new UpdateUserCommand(id, dto), cancellationToken);

            return MapToResponse(result);
        }

        [HttpPost("archive/{id:int}")]
        [Authorize(Policy = ClaimKeys.UsersArchive)]
        public async Task<IActionResult> ToggleArchive(int id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new ToggleUserArchiveCommand(id, GetCurrentUserId()), cancellationToken);

            return MapToResponse(result);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = ClaimKeys.UsersDelete)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new DeleteUserCommand(id, GetCurrentUserId()), cancellationToken);

            return MapToResponse(result);
        }
    }
}
