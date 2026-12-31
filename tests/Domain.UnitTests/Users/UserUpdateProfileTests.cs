using EnglishSprint.Domain.Users;
using FluentAssertions;

namespace EnglishSprint.Domain.UnitTests.Users;

public class UserUpdateProfileTests
{
    private static User CreateTestUser() =>
        User.Register(
            Username.Create("original-user"),
            DisplayName.Create("Original Name"),
            EmailAddress.Create("original@example.com"),
            PasswordHash.Create("hashed-password"),
            UserRole.User,
            DateTimeOffset.UtcNow);

    [Fact]
    public void UpdateProfile_WithNewDisplayName_ShouldUpdateDisplayName()
    {
        var user = CreateTestUser();

        user.UpdateProfile(DisplayName.Create("New Name"), null);

        user.DisplayName.Value.Should().Be("New Name");
    }

    [Fact]
    public void UpdateProfile_WithNewEmail_ShouldUpdateEmail()
    {
        var user = CreateTestUser();

        user.UpdateProfile(null, EmailAddress.Create("new@example.com"));

        user.Email.Value.Should().Be("new@example.com");
        user.Username.Value.Should().Be("original-user");
    }

    [Fact]
    public void UpdateProfile_WithSameEmail_ShouldNotChangeState()
    {
        var user = CreateTestUser();
        user.ClearDomainEvents();

        user.UpdateProfile(null, EmailAddress.Create("original@example.com"));

        user.Email.Value.Should().Be("original@example.com");
        user.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void UpdateProfile_WithBothFields_ShouldUpdateBoth()
    {
        var user = CreateTestUser();

        user.UpdateProfile(
            DisplayName.Create("Updated Name"),
            EmailAddress.Create("updated@example.com"));

        user.DisplayName.Value.Should().Be("Updated Name");
        user.Email.Value.Should().Be("updated@example.com");
    }

    [Fact]
    public void UpdateProfile_WithNullFields_ShouldNotChangeAndShouldNotRaiseEvent()
    {
        var user = CreateTestUser();
        user.ClearDomainEvents();

        user.UpdateProfile(null, null);

        user.DisplayName.Value.Should().Be("Original Name");
        user.Email.Value.Should().Be("original@example.com");
        user.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void UpdateProfile_ShouldRaiseUserProfileUpdatedEvent()
    {
        var user = CreateTestUser();
        user.ClearDomainEvents();

        user.UpdateProfile(DisplayName.Create("New Name"), null);

        user.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<UserProfileUpdatedEvent>()
            .Which.UserId.Should().Be(user.Id);
    }
}
