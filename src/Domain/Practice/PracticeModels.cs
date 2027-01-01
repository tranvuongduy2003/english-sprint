using EnglishSprint.Domain.Questions;

namespace EnglishSprint.Domain.Practice;

public enum PracticeSessionState
{
    InProgress,
    Paused,
    Completed,
    Abandoned
}

public enum PracticeItemState
{
    Unseen,
    Presented,
    Draft,
    Confirmed,
    Skipped
}

public enum PracticeOutcome
{
    Success,
    SessionUnavailable,
    InvalidOrdinal,
    NonCurrentItem,
    UndeliveredItem,
    LockedItem,
    StaleRevision,
    InvalidDraft,
    MalformedConfirmation,
    UnprocessedItem,
    FinalOrdinal
}

public sealed record PracticeResult<T> where T : class
{
    private PracticeResult(PracticeOutcome outcome, T? value)
    {
        Outcome = outcome;
        Value = value;
    }

    public PracticeOutcome Outcome { get; }
    public T? Value { get; }

    internal static PracticeResult<T> Success(T value) => new(PracticeOutcome.Success, value);

    internal static PracticeResult<T> Failure(PracticeOutcome outcome) => new(outcome, null);
}

public sealed record PracticeDelivery(PracticeItemView Item, bool FirstDelivery);

public sealed record PracticeItemView(
    int Ordinal,
    LearnerQuestion Question,
    PracticeItemState State,
    long Revision,
    QuestionResponse? Response,
    PracticeConfirmation? Confirmation);

public sealed record PracticeDraft(long Revision, QuestionResponse? Response);

public sealed record PracticeConfirmation(long Revision, bool IsCorrect, string CanonicalAnswerDisplay, string ExplanationVi);

public sealed record PracticeProgress(int Total, int Correct, int Incorrect, int Skipped, int Unanswered)
{
    public int Processed => Correct + Incorrect + Skipped;

    public decimal? Accuracy => Correct + Incorrect == 0 ? null : (decimal)Correct / (Correct + Incorrect);
}

public sealed record PracticeSummary(PracticeSessionState State, PracticeProgress Progress);
