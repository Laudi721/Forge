namespace Forge.Application.Features.Contractors.Commands
{
    public sealed record DeleteContractorCommand(int Id) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class DeleteContractorCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<DeleteContractorCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(DeleteContractorCommand request, CancellationToken cancellationToken)
        {
            var contractor = await context.Set<Contractor>()
                .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

            if (contractor is null)
                return OperationResult<MediatR.Unit>.NotFound($"Kontrahent #{request.Id} nie istnieje.");

            context.Set<Contractor>().Remove(contractor);

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.Contractors, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, $"Kontrahent '{contractor.Name}' został usunięty.");
        }
    }
}
