using FluentValidation;
using FinOps.Application.Common.Validation;
using FinOps.Application.Modules.Auth.Dtos;
using FinOps.Shared.Messages;

namespace FinOps.Application.Modules.Auth.Validators;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(request => request.Email).ValidEmail();
        RuleFor(request => request.Password)
            .NotEmpty()
            .WithMessage(ValidationMessages.For(ValidationMessages.Required, "Password"));
    }
}

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(request => request.CurrentPassword)
            .NotEmpty()
            .WithMessage(ValidationMessages.For(ValidationMessages.Required, "Current password"));

        RuleFor(request => request.NewPassword).StrongPassword();
    }
}
