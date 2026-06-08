using FluentValidation;

namespace Forge.Application.Features.Stations.Requests
{
    public sealed class WorkStationUpdateRequestValidator : AbstractValidator<WorkStationUpdateRequest>
    {
        public WorkStationUpdateRequestValidator()
        {
            RuleFor(x => x.Code)
                .NotEmpty().WithMessage("Kod stanowiska jest wymagany.")
                .MaximumLength(20).WithMessage("Kod stanowiska może mieć maksymalnie 20 znaków.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Nazwa stanowiska jest wymagana.")
                .MinimumLength(2).WithMessage("Nazwa stanowiska musi mieć co najmniej 2 znaki.")
                .MaximumLength(100).WithMessage("Nazwa stanowiska może mieć maksymalnie 100 znaków.");

            RuleFor(x => x.OperationTypeIds)
                .NotNull().WithMessage("Lista typów operacji jest wymagana.")
                .Must(ids => ids.Distinct().Count() == ids.Count)
                .WithMessage("Lista typów operacji zawiera duplikaty.");
        }
    }
}
