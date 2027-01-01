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

    public QuestionScore Score(QuestionResponse? response) => (Kind, response) switch
    {
        (QuestionKind.Choice or QuestionKind.Listen, OptionQuestionResponse option) when option.Kind == Kind =>
            ScoreOption(option.OptionId),
        (QuestionKind.Fill, FillQuestionResponse fill) => ScoreFill(fill.Text),
        (QuestionKind.Order, OrderQuestionResponse order) => ScoreOrder(order.TokenIds),
        _ => QuestionScore.Malformed
    };

    public LearnerQuestion ToLearnerQuestion() => Kind switch
    {
        QuestionKind.Choice => new LearnerChoiceQuestion(QuestionId, VersionId, Prompt, Options),
        QuestionKind.Fill => new LearnerFillQuestion(QuestionId, VersionId, Prompt),
        QuestionKind.Order => new LearnerOrderQuestion(QuestionId, VersionId, Prompt, Tokens, _content.Joiner!.Value),
        QuestionKind.Listen => new LearnerListenQuestion(QuestionId, VersionId, Prompt, Options, _content.MediaReference!.Value),
        _ => throw new InvalidOperationException("A validated question kind is required.")
    };

    internal (string CanonicalAnswerDisplay, string ExplanationVi) GetConfirmationDisplay()
    {
        var canonicalAnswerDisplay = Kind switch
        {
            QuestionKind.Choice or QuestionKind.Listen => Options.Single(option => option.Id == _content.CorrectOptionId).Label,
            QuestionKind.Fill => _content.CanonicalAnswer!,
            QuestionKind.Order => GetCanonicalOrderDisplay(),
            _ => throw new InvalidOperationException("A validated question kind is required.")
        };

        return (canonicalAnswerDisplay, _content.ExplanationVi!);
    }

    private string GetCanonicalOrderDisplay()
    {
        var tokenValues = Tokens.ToDictionary(token => token.Id, token => token.Value);
        var separator = _content.Joiner == OrderJoiner.Space ? " " : string.Empty;
        return string.Join(separator, _content.CanonicalTokenIds!.Select(id => tokenValues[id]));
    }

    private QuestionScore ScoreOption(int optionId)
    {
        if (!Options.Any(option => option.Id == optionId))
        {
            return QuestionScore.Malformed;
        }

        return optionId == _content.CorrectOptionId ? QuestionScore.Correct : QuestionScore.Incorrect;
    }

    private QuestionScore ScoreFill(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return QuestionScore.Malformed;
        }

        var matches = string.Equals(text, _content.CanonicalAnswer, StringComparison.Ordinal)
            || (_content.Aliases?.Contains(text, StringComparer.Ordinal) ?? false);
        return matches ? QuestionScore.Correct : QuestionScore.Incorrect;
    }

    private QuestionScore ScoreOrder(IReadOnlyList<int> tokenIds)
    {
        if (tokenIds.Count != Tokens.Count)
        {
            return QuestionScore.Malformed;
        }

        var tokenValues = Tokens.ToDictionary(token => token.Id, token => token.Value);
        var canonicalIds = _content.CanonicalTokenIds!;
        var usedIds = new HashSet<int>();
        var valuesMatch = true;

        for (var index = 0; index < tokenIds.Count; index++)
        {
            var id = tokenIds[index];
            if (!tokenValues.TryGetValue(id, out var tokenValue) || !usedIds.Add(id))
            {
                return QuestionScore.Malformed;
            }

            if (!string.Equals(tokenValue, tokenValues[canonicalIds[index]], StringComparison.Ordinal))
            {
                valuesMatch = false;
            }
        }

        return valuesMatch ? QuestionScore.Correct : QuestionScore.Incorrect;
    }

    private static IReadOnlyList<T>? Copy<T>(IReadOnlyList<T>? values) =>
        values is null ? null : Array.AsReadOnly(values.ToArray());
}
