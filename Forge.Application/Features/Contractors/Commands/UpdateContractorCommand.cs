using Forge.Application.Features.Contractors.Requests;

namespace Forge.Application.Features.Contractors.Commands
{
    public sealed record UpdateContractorCommand(int Id, ContractorUpdateRequest Dto) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class UpdateContractorCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<UpdateContractorCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(UpdateContractorCommand request, CancellationToken cancellationToken)
        {
            var contractor = await context.Set<Contractor>()
                .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

            if (contractor is null)
                return OperationResult<MediatR.Unit>.NotFound($"Kontrahent #{request.Id} nie istnieje.");

            var name = request.Dto.Name.Trim();
            var code = request.Dto.Code.Trim();

            var codeTaken = await context.Set<Contractor>()
                .AnyAsync(c => c.Id != request.Id && c.Code == code, cancellationToken);

            if (codeTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Kontrahent o kodzie '{code}' już istnieje.");

            var nameTaken = await context.Set<Contractor>()
                .AnyAsync(c => c.Id != request.Id && c.Name == name, cancellationToken);

            if (nameTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Kontrahent o nazwie '{name}' już istnieje.");

            contractor.Name = name;
            contractor.Code = code;

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.Contractors, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, $"Kontrahent '{name}' został zaktualizowany.");
        }
    }
}
