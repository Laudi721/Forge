using Forge.Application.Features.Technologies.Commands;
using Forge.Application.Features.Technologies.Queries;
using Forge.Application.Features.Technologies.Requests;
using Forge.Common.Dtos.Technology;
using Forge.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;

namespace Forge.Desk.WebApi.Controllers
{
    public class TechnologiesController : ForgeBaseController
    {
        private readonly ISender _mediator;

        public TechnologiesController(ISender mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Authorize(Policy = ClaimKeys.TechnologiesRead)]
        public async Task<ActionResult<IReadOnlyList<TechnologyDto>>> Get(CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetTechnologyQuery(), cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = ClaimKeys.TechnologiesRead)]
        public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetTechnologyByIdQuery(id), cancellationToken);

            return MapToResponse(result);
        }

        [HttpPost]
        [Authorize(Policy = ClaimKeys.TechnologiesCreate)]
        public async Task<IActionResult> Create([FromBody] TechnologyCreateRequest request, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new CreateTechnologyCommand(request), cancellationToken);

            return MapToResponse(result, successStatusCode: StatusCodes.Status201Created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = ClaimKeys.TechnologiesUpdate)]
        public async Task<IActionResult> Update(int id, [FromBody] TechnologyUpdateRequest request, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new UpdateTechnologyCommand(id, request), cancellationToken);

            return MapToResponse(result);
        }
    }
}
