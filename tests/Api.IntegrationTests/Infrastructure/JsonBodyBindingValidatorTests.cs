using EnglishSprint.Api.Http.Binding;
using FluentAssertions;

namespace EnglishSprint.Api.IntegrationTests.Infrastructure;

public sealed class JsonBodyBindingValidatorTests
{
    [Fact]
    public void MissingBody_IsIncomplete()
    {
        JsonBodyBindingValidator.IsIncomplete<SampleRequest>(null).Should().BeTrue();
    }

    [Fact]
    public void ZeroValueAndMissingOptionalValue_CompleteTheBody()
    {
        var request = new SampleRequest(Count: 0, OptionalCount: null);

        JsonBodyBindingValidator.IsIncomplete(request).Should().BeFalse();
    }

    private sealed record SampleRequest(int Count, int? OptionalCount);
}
