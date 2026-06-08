using Forge.Application.Features.Contractors.Commands;
using Forge.Application.Features.Contractors.Queries;
using Forge.Application.Features.Contractors.Requests;
using Forge.Common.Dtos.ProductionOrder;
using Forge.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;

namespace Forge.Desk.WebApi.Controllers
{
    public class ContractorsController : ForgeBaseController
    {
        private readonly ISender _mediator;

        public ContractorsController(ISender mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Authorize(Policy = ClaimKeys.ContractorsRead)]
        public async Task<ActionResult<IReadOnlyList<ContractorDto>>> Get(CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetContractorQuery(), cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = ClaimKeys.ContractorsRead)]
        public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetContractorByIdQuery(id), cancellationToken);

            return MapToResponse(result);
        }

        [HttpPost]
        [Authorize(Policy = ClaimKeys.ContractorsCreate)]
        public async Task<IActionResult> Create([FromBody] ContractorCreateRequest request, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new CreateContractorCommand(request), cancellationToken);

            return MapToResponse(result, successStatusCode: StatusCodes.Status201Created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = ClaimKeys.ContractorsUpdate)]
        public async Task<IActionResult> Update(int id, [FromBody] ContractorUpdateRequest request, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new UpdateContractorCommand(id, request), cancellationToken);

            return MapToResponse(result);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = ClaimKeys.ContractorsDelete)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new DeleteContractorCommand(id), cancellationToken);

            return MapToResponse(result);
        }
    }
}
