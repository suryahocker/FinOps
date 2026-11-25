using FluentValidation;
using FinOps.Application.Common.Validation;
using FinOps.Application.Modules.Users.Dtos;
using FinOps.Shared.Constants;
using FinOps.Shared.Messages;

namespace FinOps.Application.Modules.Users.Validators;

public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(request => request.Email).ValidEmail();
        RuleFor(request => request.FullName).RequiredText("Full name", FieldLengths.Name);
        RuleFor(request => request.Password).StrongPassword();
        RuleFor(request => request.Roles)
            .NotEmpty().WithMessage(ValidationMessages.AtLeastOneRole);
    }
}

public sealed class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator() =>
        RuleFor(request => request.FullName).RequiredText("Full name", FieldLengths.Name);
}

public sealed class SetUserRolesRequestValidator : AbstractValidator<SetUserRolesRequest>
{
    public SetUserRolesRequestValidator() =>
        RuleFor(request => request.Roles).NotEmpty().WithMessage(ValidationMessages.AtLeastOneRole);
}

public sealed class ResetUserPasswordRequestValidator : AbstractValidator<ResetUserPasswordRequest>
{
    public ResetUserPasswordRequestValidator() =>
        RuleFor(request => request.NewPassword).StrongPassword();
}

public sealed class UserListQueryValidator : PagedQueryValidator<UserListQuery>
{
    public UserListQueryValidator() =>
        RuleFor(query => query.Search).OptionalText("Search", FieldLengths.Name);
}
