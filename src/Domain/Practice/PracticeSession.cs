using EnglishSprint.Domain.Exceptions;
using EnglishSprint.Domain.Questions;

namespace EnglishSprint.Domain.Practice;

public sealed class PracticeSession
{
    private readonly PracticeItem[] _items;

    private PracticeSession(int grade, PracticeItem[] items)
    {
        Grade = grade;
        _items = items;
    }

    public int Grade { get; }
    public int CurrentOrdinal { get; private set; } = 1;
    public PracticeSessionState State { get; private set; } = PracticeSessionState.InProgress;
    public PracticeProgress Progress => CountProgress();

    private PracticeItem CurrentItem => _items[CurrentOrdinal - 1];

    public static PracticeSession Start(
        int grade,
        IEnumerable<QuestionVersion> candidates,
        IReadOnlyDictionary<long, int> exposures,
        Random random)
    {
        if (!QuestionVersionValidation.IsSupportedGrade(grade))
        {
            throw new BusinessRuleValidationException("PRACTICE_GRADE_UNSUPPORTED", "The practice grade must be 3, 4, or 5.");
        }

        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(exposures);
        ArgumentNullException.ThrowIfNull(random);

        var questionIds = new HashSet<long>();
        var versionIds = new HashSet<long>();
        var byExposure = new SortedDictionary<int, List<QuestionVersion>>();

        foreach (var version in candidates)
        {
            ArgumentNullException.ThrowIfNull(version);
            if (version.Grade != grade)
            {
                continue;
            }

            if (!questionIds.Add(version.QuestionId))
            {
                throw new BusinessRuleValidationException("PRACTICE_QUESTION_DUPLICATE", "A selected question ID is repeated.");
            }

            if (!versionIds.Add(version.VersionId))
            {
                throw new BusinessRuleValidationException("PRACTICE_VERSION_DUPLICATE", "A selected version ID is repeated.");
            }

            var exposure = exposures.GetValueOrDefault(version.QuestionId);
            if (exposure < 0)
            {
                throw new BusinessRuleValidationException("PRACTICE_EXPOSURE_NEGATIVE", "A selected question has a negative exposure count.");
            }

            if (!byExposure.TryGetValue(exposure, out var group))
            {
                group = [];
                byExposure.Add(exposure, group);
            }

            group.Add(version);
        }

        if (byExposure.Count == 0)
        {
            throw new BusinessRuleValidationException("PRACTICE_POOL_EMPTY", "The practice pool has no questions for the selected grade.");
        }

        foreach (var group in byExposure.Values)
        {
            for (var index = group.Count - 1; index > 0; index--)
            {
                var swapIndex = random.Next(index + 1);
                (group[index], group[swapIndex]) = (group[swapIndex], group[index]);
            }
        }

        var items = byExposure.Values.SelectMany(group => group).Select(version => new PracticeItem(version)).ToArray();
        return new PracticeSession(grade, items);
    }

    public PracticeResult<PracticeDelivery> DeliverCurrent()
    {
        if (State != PracticeSessionState.InProgress)
        {
            return PracticeResult<PracticeDelivery>.Failure(PracticeOutcome.SessionUnavailable);
        }

        var item = CurrentItem;
        var firstDelivery = item.State == PracticeItemState.Unseen;
        if (firstDelivery)
        {
            item.State = PracticeItemState.Presented;
        }

        return PracticeResult<PracticeDelivery>.Success(new(item.ToView(CurrentOrdinal), firstDelivery));
    }

    public PracticeItemView? Review(int ordinal)
    {
        var item = FindItem(ordinal);
        return item is null || item.State == PracticeItemState.Unseen ? null : item.ToView(ordinal);
    }

    public PracticeResult<PracticeDraft> SaveDraft(int ordinal, long expectedRevision, QuestionResponse? response)
    {
        var outcome = CheckEditableItem(ordinal, expectedRevision);
        if (outcome != PracticeOutcome.Success)
        {
            return PracticeResult<PracticeDraft>.Failure(outcome);
        }

        var item = CurrentItem;
        if (!IsValidDraft(item.Version, response))
        {
            return PracticeResult<PracticeDraft>.Failure(PracticeOutcome.InvalidDraft);
        }

        item.Revision = checked(item.Revision + 1);
        item.Response = response;
        item.State = response is null ? PracticeItemState.Presented : PracticeItemState.Draft;
        return PracticeResult<PracticeDraft>.Success(new(item.Revision, response));
    }

    public PracticeResult<PracticeConfirmation> Confirm(int ordinal, long expectedRevision)
    {
        if (FindItem(ordinal)?.Confirmation is { } existing)
        {
            return existing.Revision == expectedRevision
                ? PracticeResult<PracticeConfirmation>.Success(existing)
                : PracticeResult<PracticeConfirmation>.Failure(PracticeOutcome.StaleRevision);
        }

        var outcome = CheckEditableItem(ordinal, expectedRevision);
        if (outcome != PracticeOutcome.Success)
        {
            return PracticeResult<PracticeConfirmation>.Failure(outcome);
        }

        var item = CurrentItem;
        var score = item.Version.Score(item.Response);
        if (score == QuestionScore.Malformed)
        {
            return PracticeResult<PracticeConfirmation>.Failure(PracticeOutcome.MalformedConfirmation);
        }

        var (canonicalAnswerDisplay, explanationVi) = item.Version.GetConfirmationDisplay();
        var confirmation = new PracticeConfirmation(item.Revision, score == QuestionScore.Correct, canonicalAnswerDisplay, explanationVi);
        item.Confirmation = confirmation;
        item.State = PracticeItemState.Confirmed;
        return PracticeResult<PracticeConfirmation>.Success(confirmation);
    }

    public PracticeOutcome Skip(int ordinal, long expectedRevision)
    {
        var outcome = CheckCurrentItem(ordinal);
        if (outcome != PracticeOutcome.Success)
        {
            return outcome;
        }

        var item = CurrentItem;
        if (item.State == PracticeItemState.Skipped)
        {
            return item.Revision == expectedRevision ? PracticeOutcome.Success : PracticeOutcome.StaleRevision;
        }

        outcome = CheckEditableRevision(item, expectedRevision);
        if (outcome == PracticeOutcome.Success)
        {
            item.State = PracticeItemState.Skipped;
        }

        return outcome;
    }

    public PracticeOutcome Advance(int ordinal)
    {
        var outcome = CheckCurrentItem(ordinal);
        if (outcome != PracticeOutcome.Success)
        {
            return outcome;
        }

        if (CurrentItem.State is not (PracticeItemState.Confirmed or PracticeItemState.Skipped))
        {
            return PracticeOutcome.UnprocessedItem;
        }

        if (CurrentOrdinal == _items.Length)
        {
            return PracticeOutcome.FinalOrdinal;
        }

        CurrentOrdinal++;
        return PracticeOutcome.Success;
    }

    public PracticeOutcome Pause() => ChangeActiveState(PracticeSessionState.Paused);

    public PracticeOutcome Resume() => ChangeActiveState(PracticeSessionState.InProgress);

    public PracticeSummary Finish()
    {
        var progress = Progress;
        if (State is PracticeSessionState.InProgress or PracticeSessionState.Paused)
        {
            State = progress.Unanswered == 0 ? PracticeSessionState.Completed : PracticeSessionState.Abandoned;
        }

        return new PracticeSummary(State, progress);
    }

    private PracticeOutcome ChangeActiveState(PracticeSessionState state)
    {
        if (State is PracticeSessionState.Completed or PracticeSessionState.Abandoned)
        {
            return PracticeOutcome.SessionUnavailable;
        }

        State = state;
        return PracticeOutcome.Success;
    }

    private PracticeItem? FindItem(int ordinal) => IsValidOrdinal(ordinal) ? _items[ordinal - 1] : null;

    private bool IsValidOrdinal(int ordinal) => ordinal >= 1 && ordinal <= _items.Length;

    private PracticeOutcome CheckCurrentItem(int ordinal)
    {
        if (State != PracticeSessionState.InProgress)
        {
            return PracticeOutcome.SessionUnavailable;
        }

        if (!IsValidOrdinal(ordinal))
        {
            return PracticeOutcome.InvalidOrdinal;
        }

        return ordinal == CurrentOrdinal ? PracticeOutcome.Success : PracticeOutcome.NonCurrentItem;
    }

    private PracticeOutcome CheckEditableItem(int ordinal, long expectedRevision)
    {
        var outcome = CheckCurrentItem(ordinal);
        return outcome == PracticeOutcome.Success ? CheckEditableRevision(CurrentItem, expectedRevision) : outcome;
    }

    private static PracticeOutcome CheckEditableRevision(PracticeItem item, long expectedRevision) => item.State switch
    {
        PracticeItemState.Unseen => PracticeOutcome.UndeliveredItem,
        PracticeItemState.Confirmed or PracticeItemState.Skipped => PracticeOutcome.LockedItem,
        _ when item.Revision != expectedRevision => PracticeOutcome.StaleRevision,
        _ => PracticeOutcome.Success
    };

    private static bool IsValidDraft(QuestionVersion version, QuestionResponse? response) => (version.Kind, response) switch
    {
        (_, null) => true,
        (QuestionKind.Choice or QuestionKind.Listen, OptionQuestionResponse option) when option.Kind == version.Kind =>
            version.Options.Any(candidate => candidate.Id == option.OptionId),
        (QuestionKind.Fill, FillQuestionResponse) => true,
        (QuestionKind.Order, OrderQuestionResponse order) => HasValidDraftTokens(version.Tokens, order.TokenIds),
        _ => false
    };

    private static bool HasValidDraftTokens(IReadOnlyList<QuestionToken> tokens, IReadOnlyList<int> tokenIds)
    {
        var availableIds = tokens.Select(token => token.Id).ToHashSet();
        return tokenIds.All(availableIds.Remove);
    }

    private PracticeProgress CountProgress()
    {
        var correct = 0;
        var incorrect = 0;
        var skipped = 0;

        foreach (var item in _items)
        {
            switch (item.State)
            {
                case PracticeItemState.Confirmed when item.Confirmation!.IsCorrect:
                    correct++;
                    break;
                case PracticeItemState.Confirmed:
                    incorrect++;
                    break;
                case PracticeItemState.Skipped:
                    skipped++;
                    break;
            }
        }

        var unanswered = _items.Length - correct - incorrect - skipped;
        return new PracticeProgress(_items.Length, correct, incorrect, skipped, unanswered);
    }

    private sealed class PracticeItem(QuestionVersion version)
    {
        private LearnerQuestion? _learnerQuestion;

        public QuestionVersion Version { get; } = version;
        public PracticeItemState State { get; set; } = PracticeItemState.Unseen;
        public long Revision { get; set; }
        public QuestionResponse? Response { get; set; }
        public PracticeConfirmation? Confirmation { get; set; }

        public PracticeItemView ToView(int ordinal) =>
            new(ordinal, _learnerQuestion ??= Version.ToLearnerQuestion(), State, Revision, Response, Confirmation);
    }
}
