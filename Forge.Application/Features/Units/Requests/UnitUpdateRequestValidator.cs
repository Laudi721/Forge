using FluentValidation;

namespace Forge.Application.Features.Units.Requests
{
    public sealed class UnitUpdateRequestValidator : AbstractValidator<UnitUpdateRequest>
    {
        public UnitUpdateRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Nazwa jednostki jest wymagana.")
                .MaximumLength(100).WithMessage("Nazwa jednostki może mieć maksymalnie 100 znaków.");

            RuleFor(x => x.Code)
                .NotEmpty().WithMessage("Kod jednostki jest wymagany.")
                .MaximumLength(20).WithMessage("Kod jednostki może mieć maksymalnie 20 znaków.");
        }
    }
}
