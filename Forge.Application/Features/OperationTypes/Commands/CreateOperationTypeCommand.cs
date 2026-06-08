using Forge.Application.Common;
using Forge.Application.Features.OperationTypes.Requests;
using Forge.Database;
using Forge.Database.Models;
using Forge.Realtime;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.OperationTypes.Commands
{
    public sealed record CreateOperationTypeCommand(CreateOperationTypeRequest Dto) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class CreateOperationTypeCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<CreateOperationTypeCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(CreateOperationTypeCommand request, CancellationToken cancellationToken)
        {
            var name = request.Dto.Name.Trim();

            var nameTaken = await context.Set<OperationType>()
                .AnyAsync(x => x.Name == name, cancellationToken);

            if (nameTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Typ operacji '{name}' już istnieje.");

            context.Set<OperationType>().Add(new OperationType
            {
                Name = name,
            });

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.OperationTypes, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, $"Typ operacji '{name}' został utworzony.");
        }
    }
}
