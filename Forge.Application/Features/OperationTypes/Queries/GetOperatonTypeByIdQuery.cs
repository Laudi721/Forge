using System;
using System.Collections.Generic;
using System.Text;
using Forge.Common.Dtos;

namespace Forge.Application.Features.OperationTypes.Queries
{
    public sealed record GetOperatonTypeByIdQuery(int Id) : IRequest<OperationResult<OperationTypeDto>>;
    
    public sealed class GetOperatonTypeByIdQueryHandler(ForgeDbContext context) : IRequestHandler<GetOperatonTypeByIdQuery, OperationResult<OperationTypeDto>>
    {
        public async Task<OperationResult<OperationTypeDto>> Handle(GetOperatonTypeByIdQuery request, CancellationToken cancellationToken)
        {
            var operationType = await context.Set<OperationType>()
                .Where(ot => ot.Id == request.Id)
                .Select(ot => new OperationTypeDto
                {
                    Id = ot.Id,
                    Name = ot.Name,
                }).FirstOrDefaultAsync(cancellationToken);

            return operationType is null
                ? OperationResult<OperationTypeDto>.NotFound($"Typ operacji #{request.Id} nie istnieje.")
                : OperationResult<OperationTypeDto>.Ok(operationType);
        }
    }
}
