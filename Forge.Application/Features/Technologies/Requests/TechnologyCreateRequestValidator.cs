using FluentValidation;

namespace Forge.Application.Features.Technologies.Requests
{
    public sealed class TechnologyCreateRequestValidator : AbstractValidator<TechnologyCreateRequest>
    {
        public TechnologyCreateRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Nazwa technologii jest wymagana.")
                .MaximumLength(200).WithMessage("Nazwa może mieć maksymalnie 200 znaków.");

            RuleFor(x => x.Description)
                .MaximumLength(2000).WithMessage("Opis może mieć maksymalnie 2000 znaków.");

            RuleFor(x => x.ProductId)
                .GreaterThan(0).WithMessage("Wybierz produkt.");

            RuleFor(x => x.Operations)
                .NotNull().WithMessage("Lista operacji jest wymagana.")
                .Must(ops => ops.Count > 0).WithMessage("Dodaj co najmniej jedną operację.");

            RuleForEach(x => x.Operations).SetValidator(new OperationTechnologyRequestValidator());

            // Spójność grafu operacji (ClientId/PreviousClientIds) liczona razem.
            RuleFor(x => x.Operations).Custom((ops, ctx) =>
            {
                var (ok, error) = TechnologyGraphValidator.ValidateGraph(ops);
                if (!ok) ctx.AddFailure(error!);
            });
        }
    }
}
