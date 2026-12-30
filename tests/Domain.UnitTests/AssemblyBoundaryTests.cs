using EnglishSprint.Application.Abstractions.Auth;
using EnglishSprint.Application.Abstractions.Persistence;
using EnglishSprint.Domain.Users;
using FluentAssertions;

namespace EnglishSprint.Domain.UnitTests;

public class AssemblyBoundaryTests
{
    [Fact]
    public void UserAggregate_IsPresent()
    {
        typeof(User).Assembly.Should().BeSameAs(EnglishSprint.Domain.AssemblyReference.Assembly);
    }

    [Fact]
    public void ApplicationPorts_BelongToApplication()
    {
        typeof(IUserRepository).Assembly.Should().BeSameAs(EnglishSprint.Application.AssemblyReference.Assembly);
        typeof(ISessionStore).Assembly.Should().BeSameAs(EnglishSprint.Application.AssemblyReference.Assembly);
    }
}
