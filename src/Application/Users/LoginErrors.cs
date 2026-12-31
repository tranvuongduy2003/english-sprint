using EnglishSprint.Application.Common;

namespace EnglishSprint.Application.Users;

public static class LoginErrors
{
    public const string InvalidCredentialsCode = "INVALID_CREDENTIALS";

    public static readonly Error InvalidCredentials = Error.Unauthorized(
        InvalidCredentialsCode,
        "Username or password is incorrect.");
}
