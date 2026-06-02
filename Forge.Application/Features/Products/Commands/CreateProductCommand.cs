using Forge.Application.Features.Products.Requests;
using UnitEntity = Forge.Database.Models.Unit;

namespace Forge.Application.Features.Products.Commands
{
    public sealed record CreateProductCommand(ProductCreateRequest Dto) : IRequest<OperationResult<MediatR.Unit>>;

    public sealed class CreateProductCommandHandler(ForgeDbContext context,
        IRealtimeNotifier notifier) : IRequestHandler<CreateProductCommand, OperationResult<MediatR.Unit>>
    {
        public async Task<OperationResult<MediatR.Unit>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
        {
            var name = request.Dto.Name.Trim();
            var code = request.Dto.Code.Trim();

            var codeTaken = await context.Set<Product>()
                .AnyAsync(p => p.Code == code, cancellationToken);

            if (codeTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Produkt o kodzie '{code}' już istnieje.");

            var nameTaken = await context.Set<Product>()
                .AnyAsync(p => p.Name == name, cancellationToken);

            if (nameTaken)
                return OperationResult<MediatR.Unit>.Conflict($"Produkt o nazwie '{name}' już istnieje.");

            var unitExists = await context.Set<UnitEntity>()
                .AnyAsync(u => u.Id == request.Dto.UnitId, cancellationToken);

            if (!unitExists)
                return OperationResult<MediatR.Unit>.BadRequest("Wskazana jednostka nie istnieje.");

            context.Set<Product>().Add(new Product
            {
                Name = name,
                Code = code,
                UnitId = request.Dto.UnitId
            });

            await context.SaveChangesAsync(cancellationToken);
            await notifier.EntityChangedAsync(RealtimeEntities.Products, cancellationToken: cancellationToken);

            return OperationResult<MediatR.Unit>.Ok(MediatR.Unit.Value, $"Produkt '{name}' został utworzony.");
        }
    }
}
