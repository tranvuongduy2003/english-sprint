using EnglishSprint.Domain.Exceptions;
using EnglishSprint.Domain.Users;
using FluentAssertions;

namespace EnglishSprint.Domain.UnitTests.Users;

public sealed class UsernameTests
{
    [Theory]
    [InlineData("  Sprinter.One_2-3  ", "sprinter.one_2-3")]
    [InlineData("7", "7")]
    public void Create_WhenValid_NormalizesUsername(string input, string expected)
    {
        Username.Create(input).Value.Should().Be(expected);
    }

    [Fact]
    public void Create_WhenTrimmedLengthIs64_NormalizesUsername()
    {
        var username = new string('A', 64);
        Username.Create($" {username} ").Value.Should().Be(username.ToLowerInvariant());
    }

    [Fact]
    public void Create_WhenTrimmedLengthExceeds64_Throws()
    {
        var username = new string('a', 65);

        var create = () => Username.Create($" {username} ");
        create.Should().Throw<BusinessRuleValidationException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("first@example.com")]
    [InlineData("first last")]
    [InlineData(".first")]
    [InlineData("éclair")]
    public void Create_WhenInvalid_Throws(string input)
    {
        var create = () => Username.Create(input);
        create.Should().Throw<BusinessRuleValidationException>();
    }
}
