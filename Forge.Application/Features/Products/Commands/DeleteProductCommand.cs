namespace Forge.Application.Features.Products.Commands
{
    public sealed record DeleteProductCommand(int Id) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class DeleteProductCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<DeleteProductCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
        {
            var product = await context.Set<Product>()
                .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

            if (product is null)
                return OperationResult<MediatR.Unit>.NotFound($"Produkt #{request.Id} nie istnieje.");

            context.Set<Product>().Remove(product);

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.Products, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, $"Produkt '{product.Name}' został usunięty.");
        }
    }
}
