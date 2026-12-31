namespace EnglishSprint.Domain.Questions;

public abstract class QuestionResponse
{
    internal QuestionResponse(QuestionKind kind) => Kind = kind;

    public QuestionKind Kind { get; }
}

public sealed class OptionQuestionResponse(QuestionKind kind, int optionId) : QuestionResponse(kind)
{
    public int OptionId { get; } = optionId;
}

public sealed class FillQuestionResponse(string? text) : QuestionResponse(QuestionKind.Fill)
{
    public string? Text { get; } = text;
}

public sealed class OrderQuestionResponse(IReadOnlyList<int>? tokenIds) : QuestionResponse(QuestionKind.Order)
{
    public IReadOnlyList<int> TokenIds { get; } = tokenIds is null ? [] : Array.AsReadOnly(tokenIds.ToArray());
}

public enum QuestionScore
{
    Malformed,
    Incorrect,
    Correct
}
