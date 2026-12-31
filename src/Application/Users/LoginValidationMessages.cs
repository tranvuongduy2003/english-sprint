namespace EnglishSprint.Application.Users;

internal static class LoginValidationMessages
{
    public const string UsernameRequired = "Username is required.";

    public const string UsernameInvalid = "Username must start with a letter or digit and contain up to 64 ASCII letters, digits, dots, underscores or hyphens.";

    public const string PasswordRequired = "Password is required.";
}
