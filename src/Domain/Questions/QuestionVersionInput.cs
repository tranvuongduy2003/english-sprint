namespace EnglishSprint.Domain.Questions;

public sealed record QuestionVersionInput
{
    public long? QuestionId { get; init; }
    public long? VersionId { get; init; }
    public int? VersionNumber { get; init; }
    public int? Grade { get; init; }
    public QuestionKind Kind { get; init; }
    public string? Prompt { get; init; }
    public string? ExplanationVi { get; init; }
    public string? SourceKind { get; init; }
    public string? RightsStatus { get; init; }
    public IReadOnlyList<QuestionOption>? Options { get; init; }
    public int? CorrectOptionId { get; init; }
    public string? CanonicalAnswer { get; init; }
    public IReadOnlyList<string>? Aliases { get; init; }
    public FillComparison? FillComparison { get; init; }
    public IReadOnlyList<QuestionToken>? Tokens { get; init; }
    public IReadOnlyList<int>? CanonicalTokenIds { get; init; }
    public OrderJoiner? Joiner { get; init; }
    public long? MediaReference { get; init; }
    public string? Transcript { get; init; }

    public override string ToString() => nameof(QuestionVersionInput);
}

public readonly record struct QuestionOption(int Id, string Label);

public readonly record struct QuestionToken(int Id, string Value);
