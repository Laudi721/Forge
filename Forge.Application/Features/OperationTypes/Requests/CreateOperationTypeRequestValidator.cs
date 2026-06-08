using FluentValidation;

namespace Forge.Application.Features.OperationTypes.Requests
{
    public sealed class CreateOperationTypeRequestValidator : AbstractValidator<CreateOperationTypeRequest>
    {
        public CreateOperationTypeRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Nazwa operacji jest wymagana.")
                .MinimumLength(2).WithMessage("Nazwa operacji musi mieć co najmniej 2 znaki.")
                .MaximumLength(100).WithMessage("Nazwa operacji może mieć maksymalnie 20 znaków.");
        }
    }
}
