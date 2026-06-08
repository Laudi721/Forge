using FluentValidation;

namespace Forge.Application.Features.Users.Requests
{
    public sealed class UserCreateRequestValidator : AbstractValidator<UserCreateRequest>
    {
        public UserCreateRequestValidator()
        {
            RuleFor(x => x.Login)
                .NotEmpty().WithMessage("Login jest wymagany.")
                .MaximumLength(64).WithMessage("Login może mieć maksymalnie 64 znaki.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Imię i nazwisko jest wymagane.")
                .MaximumLength(150).WithMessage("Imię i nazwisko może mieć maksymalnie 150 znaków.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Hasło jest wymagane.")
                .MinimumLength(6).WithMessage("Hasło musi mieć co najmniej 6 znaków.")
                .MaximumLength(128).WithMessage("Hasło może mieć maksymalnie 128 znaków.");

            RuleFor(x => x.RoleIds)
                .NotNull()
                .WithMessage("Lista ról nie może być pusta.");
        }
    }
}
