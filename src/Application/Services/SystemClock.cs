using EnglishSprint.Application.Abstractions.Services;

namespace EnglishSprint.Application.Services;

internal sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
