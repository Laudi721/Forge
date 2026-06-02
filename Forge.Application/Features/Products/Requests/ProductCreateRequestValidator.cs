using FluentValidation;

namespace Forge.Application.Features.Products.Requests
{
    public sealed class ProductCreateRequestValidator : AbstractValidator<ProductCreateRequest>
    {
        public ProductCreateRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Nazwa jest wymagana.")
                .MaximumLength(100).WithMessage("Nazwa nie może być dłuższa niż 100 znaków.");

            RuleFor(x => x.Code)
                .NotEmpty().WithMessage("Kod jest wymagany.")
                .MaximumLength(30).WithMessage("Kod nie może być dłuższy niż 30 znaków.");

            RuleFor(x => x.UnitId)
                .GreaterThan(0).WithMessage("Jednostka jest wymagana.");
        }
    }
}
