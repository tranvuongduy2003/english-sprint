using EnglishSprint.Application.Users;
using EnglishSprint.Domain.Users;
using FluentValidation;

namespace EnglishSprint.Application.Users.Commands;

public sealed class LoginUserCommandValidator : AbstractValidator<LoginUserCommand>
{
    public LoginUserCommandValidator()
    {
        RuleFor(command => command.Username)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(LoginValidationMessages.UsernameRequired)
            .Must(Username.IsValid)
            .WithMessage(LoginValidationMessages.UsernameInvalid);

        RuleFor(command => command.Password)
            .NotEmpty()
            .WithMessage(LoginValidationMessages.PasswordRequired);
    }
}
