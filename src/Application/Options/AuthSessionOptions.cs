namespace EnglishSprint.Application.Options;

public sealed class AuthSessionOptions
{
    public const string SectionName = "Session";

    public string CookieName { get; set; } = "EnglishSprint.Session";

    public int ExpirationHours { get; set; } = 24;
}
