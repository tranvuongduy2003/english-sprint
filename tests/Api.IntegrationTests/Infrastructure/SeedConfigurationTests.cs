using EnglishSprint.DataSeeder.Helpers;
using FluentAssertions;

namespace EnglishSprint.Api.IntegrationTests.Infrastructure;

public sealed class SeedConfigurationTests
{
    internal const string StagingConnection = "Host=synthetic.neon.tech;Database=english_sprint_staging;SSL Mode=VerifyFull";
    internal const string LocalConnection = "Host=127.0.0.1;Database=app";
    internal const string StrongOverride = "Synthetic-Override-123!";

    [Theory]
    [InlineData(null)]
    [InlineData("false")]
    public void TryCreate_WithoutOptIn_RejectsStagingConfiguration(string? enabled)
    {
        SeedConfiguration.TryCreate(enabled, "staging", null, StagingConnection, out var configuration, out _)
            .Should().BeFalse();
        configuration.Should().BeNull();
    }

    [Theory]
    [InlineData(LocalConnection)]
    [InlineData("Host=synthetic-pooler.neon.tech;Database=english_sprint_staging;SSL Mode=VerifyFull")]
    [InlineData("Host=synthetic.neon.tech;Database=english_sprint_staging;SSL Mode=Require")]
    [InlineData("Host=synthetic.neon.tech;Database=another_database;SSL Mode=VerifyFull")]
    [InlineData("Host=synthetic.example.test;Database=english_sprint_staging;SSL Mode=VerifyFull")]
    public void TryCreate_WithoutVerifiedDirectNeonStagingTarget_RejectsStagingConfiguration(string connectionString)
    {
        SeedConfiguration.TryCreate("true", "staging", null, connectionString, out var configuration, out _)
            .Should().BeFalse();
        configuration.Should().BeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("TooShort1!")]
    [InlineData("no-digits-in-this-long-value!")]
    public void TryCreate_WithInvalidOverride_RejectsInsteadOfSelectingDefault(string passwordOverride)
    {
        SeedConfiguration.TryCreate("true", "staging", passwordOverride, StagingConnection, out var configuration, out var error)
            .Should().BeFalse();
        configuration.Should().BeNull();
        error.Should().NotBeNullOrWhiteSpace();
        if (passwordOverride.Length > 0)
        {
            error.Should().NotContain(passwordOverride);
        }
    }

    [Fact]
    public void TryCreate_WithNonLoopbackLocalTarget_RejectsConfiguration()
    {
        SeedConfiguration.TryCreate("true", null, null, StagingConnection, out var configuration, out _)
            .Should().BeFalse();
        configuration.Should().BeNull();
    }
}
