namespace EnglishSprint.DataSeeder.Models;

public sealed record UserSeed(Guid Id, string Username, string DisplayName, string Email, string Role);
