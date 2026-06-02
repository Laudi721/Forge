using FluentValidation;

namespace Forge.Application.Features.Users.Requests
{
    public sealed class UserUpdateRequestValidator : AbstractValidator<UserUpdateRequest>
    {
        public UserUpdateRequestValidator()
        {
            RuleFor(x => x.Login)
                .NotEmpty().WithMessage("Login jest wymagany.")
                .MaximumLength(64).WithMessage("Login może mieć maksymalnie 64 znaki.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Imię i nazwisko jest wymagane.")
                .MaximumLength(150).WithMessage("Imię i nazwisko może mieć maksymalnie 150 znaków.");

            // Hasło opcjonalne — pusty string traktujemy jak "brak zmiany".
            // Sprawdzamy reguły tylko wtedy, gdy użytkownik faktycznie coś wpisał.
            When(x => !string.IsNullOrEmpty(x.Password), () =>
            {
                RuleFor(x => x.Password!)
                    .MinimumLength(6).WithMessage("Hasło musi mieć co najmniej 6 znaków.")
                    .MaximumLength(128).WithMessage("Hasło może mieć maksymalnie 128 znaków.");
            });

            RuleFor(x => x.RoleIds)
                .NotNull().WithMessage("Lista ról jest wymagana (może być pustą tablicą).");
        }
    }
}
