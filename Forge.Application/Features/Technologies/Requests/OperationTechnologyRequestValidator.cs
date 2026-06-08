using System.Globalization;
using System.Linq;
using FluentValidation;

namespace Forge.Application.Features.Technologies.Requests
{
    public sealed class OperationTechnologyRequestValidator : AbstractValidator<OperationTechnologyRequest>
    {
        public OperationTechnologyRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Nazwa operacji jest wymagana.")
                .MaximumLength(200).WithMessage("Nazwa może mieć maksymalnie 200 znaków.");

            RuleFor(x => x.Description)
                .MaximumLength(2000).WithMessage("Opis może mieć maksymalnie 2000 znaków.");

            RuleFor(x => x.OperationTypeId)
                .GreaterThan(0).WithMessage("Wybierz typ operacji.");

            RuleFor(x => x.ProductionRate)
                .GreaterThan(0m).WithMessage("Norma produkcji musi być większa od zera.");

            RuleFor(x => x.PlannedUnitTimeSeconds)
                .GreaterThan(0m).WithMessage("Planowany czas produkcji jednej jednostki musi być większy od zera.");

            RuleFor(x => x.WorkStationIds)
                .NotNull().WithMessage("Lista stanowisk jest wymagana.")
                .Must(ids => ids.Count > 0).WithMessage("Wybierz co najmniej jedno stanowisko.")
                .Must(ids => ids.Distinct().Count() == ids.Count)
                .WithMessage("Lista stanowisk zawiera duplikaty.");

            RuleFor(x => x.OutputProductId)
                .NotNull().WithMessage("Produkt wyjściowy jest wymagany.")
                .GreaterThan(0).When(x => x.OutputProductId.HasValue)
                .WithMessage("Niepoprawny identyfikator produktu wyjściowego.");

            RuleFor(x => x.OutputQuantity)
                .NotNull().WithMessage("Ilość produktu wyjściowego jest wymagana.")
                .GreaterThan(0m).When(x => x.OutputQuantity.HasValue)
                .WithMessage("Ilość produktu wyjściowego musi być większa od zera.");

            RuleFor(x => x.InputProductIds)
                .NotNull().WithMessage("Lista produktów wejściowych jest wymagana.")
                .Must(ids => ids.Distinct().Count() == ids.Count)
                .WithMessage("Lista produktów wejściowych zawiera duplikaty.");

            // Każdy produkt z listy `InputProductIds` musi mieć dodatnią ilość w słowniku.
            RuleFor(x => x)
                .Must(o => o.InputProductIds.All(pid =>
                {
                    var key = pid.ToString(CultureInfo.InvariantCulture);
                    return o.InputQuantities.TryGetValue(key, out var qty) && qty > 0m;
                }))
                .WithMessage("Każdy produkt wejściowy musi mieć przypisaną dodatnią ilość.")
                .When(o => o.InputProductIds != null && o.InputProductIds.Count > 0);
        }
    }
}
