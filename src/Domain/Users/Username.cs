using EnglishSprint.Domain.Abstractions;
using EnglishSprint.Domain.Exceptions;

namespace EnglishSprint.Domain.Users;

public sealed class Username : ValueObject
{
    public const int MaximumLength = 64;

    private Username(string value) => Value = value;

    public string Value { get; }

    public static Username Create(string value)
    {
        if (!IsValid(value))
        {
            throw new BusinessRuleValidationException(
                "USERNAME_INVALID",
                "Username must start with a letter or digit and contain up to 64 ASCII letters, digits, dots, underscores or hyphens.");
        }

        return new Username(value.Trim().ToLowerInvariant());
    }

    public static bool IsValid(string? value)
    {
        var trimmed = value?.Trim();
        return trimmed is { Length: > 0 and <= MaximumLength }
            && char.IsAsciiLetterOrDigit(trimmed[0])
            && trimmed.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-');
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}
