namespace EnglishSprint.Domain.Questions;

public abstract class LearnerQuestion
{
    internal LearnerQuestion(long questionId, long versionId, QuestionKind kind, string prompt)
    {
        QuestionId = questionId;
        VersionId = versionId;
        Kind = kind;
        Prompt = prompt;
    }

    public long QuestionId { get; }
    public long VersionId { get; }
    public QuestionKind Kind { get; }
    public string Prompt { get; }
}

public sealed class LearnerChoiceQuestion : LearnerQuestion
{
    internal LearnerChoiceQuestion(long questionId, long versionId, string prompt, IReadOnlyList<QuestionOption> options)
        : base(questionId, versionId, QuestionKind.Choice, prompt) => Options = options;

    public IReadOnlyList<QuestionOption> Options { get; }
}

public sealed class LearnerFillQuestion : LearnerQuestion
{
    internal LearnerFillQuestion(long questionId, long versionId, string prompt)
        : base(questionId, versionId, QuestionKind.Fill, prompt)
    {
    }
}

public sealed class LearnerOrderQuestion : LearnerQuestion
{
    internal LearnerOrderQuestion(
        long questionId, long versionId, string prompt, IReadOnlyList<QuestionToken> tokens, OrderJoiner joiner)
        : base(questionId, versionId, QuestionKind.Order, prompt)
    {
        Tokens = tokens;
        Joiner = joiner;
    }

    public IReadOnlyList<QuestionToken> Tokens { get; }
    public OrderJoiner Joiner { get; }
}

public sealed class LearnerListenQuestion : LearnerQuestion
{
    internal LearnerListenQuestion(
        long questionId, long versionId, string prompt, IReadOnlyList<QuestionOption> options, long mediaReference)
        : base(questionId, versionId, QuestionKind.Listen, prompt)
    {
        Options = options;
        MediaReference = mediaReference;
    }

    public IReadOnlyList<QuestionOption> Options { get; }
    public long MediaReference { get; }
}
