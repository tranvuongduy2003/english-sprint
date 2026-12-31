namespace EnglishSprint.Domain.Questions;

public sealed class QuestionVersion
{
    private readonly QuestionVersionInput _content;

    private QuestionVersion(QuestionVersionInput content) => _content = content;

    public long QuestionId => _content.QuestionId!.Value;
    public long VersionId => _content.VersionId!.Value;
    public int VersionNumber => _content.VersionNumber!.Value;
    public int Grade => _content.Grade!.Value;
    public QuestionKind Kind => _content.Kind;
    public string Prompt => _content.Prompt!;
    public IReadOnlyList<QuestionOption> Options => _content.Options ?? [];
    public IReadOnlyList<QuestionToken> Tokens => _content.Tokens ?? [];

    public static QuestionVersionValidation Validate(QuestionVersionInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var content = input with
        {
            Options = input.Kind is QuestionKind.Choice or QuestionKind.Listen ? Copy(input.Options) : null,
            Aliases = input.Kind == QuestionKind.Fill ? Copy(input.Aliases) : null,
            Tokens = input.Kind == QuestionKind.Order ? Copy(input.Tokens) : null,
            CanonicalTokenIds = input.Kind == QuestionKind.Order ? Copy(input.CanonicalTokenIds) : null
        };

        var issues = QuestionVersionValidation.FindIssues(content);
        return new QuestionVersionValidation(issues.Count == 0 ? new QuestionVersion(content) : null, issues.AsReadOnly());
    }

    private static IReadOnlyList<T>? Copy<T>(IReadOnlyList<T>? values) =>
        values is null ? null : Array.AsReadOnly(values.ToArray());
}
