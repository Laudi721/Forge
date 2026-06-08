using Forge.Application.Features.Contractors.Requests;

namespace Forge.Application.Features.Contractors.Commands
{
    public sealed record CreateContractorCommand(ContractorCreateRequest Dto) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class CreateContractorCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<CreateContractorCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(CreateContractorCommand request, CancellationToken cancellationToken)
        {
            var name = request.Dto.Name.Trim();
            var code = request.Dto.Code.Trim();

            var codeTaken = await context.Set<Contractor>()
                .AnyAsync(c => c.Code == code, cancellationToken);

            if (codeTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Kontrahent o kodzie '{code}' już istnieje.");

            var nameTaken = await context.Set<Contractor>()
                .AnyAsync(c => c.Name == name, cancellationToken);

            if (nameTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Kontrahent o nazwie '{name}' już istnieje.");

            context.Set<Contractor>().Add(new Contractor
            {
                Name = name,
                Code = code
            });

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.Contractors, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, $"Kontrahent '{name}' został utworzony.");
        }
    }
}
