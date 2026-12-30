using EnglishSprint.Application.Abstractions.Services;

namespace EnglishSprint.Testing.Common.Fixtures;

public sealed class TestClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UtcNow;
}
