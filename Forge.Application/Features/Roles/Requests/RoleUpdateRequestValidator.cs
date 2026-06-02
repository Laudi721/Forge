using FluentValidation;
using Forge.Common.Security;

namespace Forge.Application.Features.Roles.Requests
{
    public sealed class RoleUpdateRequestValidator : AbstractValidator<RoleUpdateRequest>
    {
        public RoleUpdateRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Nazwa roli jest wymagana.")
                .MinimumLength(2).WithMessage("Nazwa roli musi mieć co najmniej 2 znaki.")
                .MaximumLength(100).WithMessage("Nazwa roli może mieć maksymalnie 100 znaków.");

            RuleForEach(x => x.Claims)
                .Must(key => ClaimKeys.AllKeys.Contains(key))
                .WithMessage("Nieznane uprawnienie: '{PropertyValue}'.");
        }
    }
}
