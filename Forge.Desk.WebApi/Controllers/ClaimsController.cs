using Forge.Application.Features.Claims.Queries;
using Forge.Common.Dtos;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Forge.Desk.WebApi.Controllers
{
    public class ClaimsController : ForgeBaseController
    {
        private readonly ISender _mediator;

        public ClaimsController(ISender mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<ClaimsByAreaDto>>> Get(CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetClaimsQuery(), cancellationToken);
            return Ok(result);
        }
    }
}
