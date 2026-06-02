using System;
using System.Collections.Generic;
using System.Text;
using Forge.Common.Dtos;

namespace Forge.Application.Features.OperationTypes.Commands
{
    public sealed record UpdateOperationTypeCommand(OperationTypeDto dto) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class UpdateOperationTypeCommandHandler(ForgeDbContext context) : IRequestHandler<UpdateOperationTypeCommand, OperationResult<MediatR.Unit>>
    {
        public Task<OperationResult<MediatR.Unit>> Handle(UpdateOperationTypeCommand request, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
    }
}
