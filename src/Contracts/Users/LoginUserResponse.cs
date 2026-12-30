namespace EnglishSprint.Contracts.Users;

public sealed record LoginUserResponse(Guid UserId, string DisplayName, string Email, string Role);
