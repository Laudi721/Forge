using FluentValidation;

namespace Forge.Application.Features.Contractors.Requests
{
    public sealed class ContractorUpdateRequestValidator : AbstractValidator<ContractorUpdateRequest>
    {
        public ContractorUpdateRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Nazwa jest wymagana.")
                .MaximumLength(200).WithMessage("Nazwa nie może być dłuższa niż 200 znaków.");

            RuleFor(x => x.Code)
                .NotEmpty().WithMessage("Kod jest wymagany.")
                .MaximumLength(30).WithMessage("Kod nie może być dłuższy niż 30 znaków.");
        }
    }
}
