using System;
using System.Collections.Generic;
using System.Text;

namespace Forge.Application.Features.OperationTypes.Commands
{
    public sealed record DeleteOperationTypeCommand(int id) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class DeleteOperationTypeCommandHandler(ForgeDbContext context) : IRequestHandler<DeleteOperationTypeCommand, OperationResult<MediatR.Unit>>
    {
        public Task<OperationResult<MediatR.Unit>> Handle(DeleteOperationTypeCommand request, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
    }
}
