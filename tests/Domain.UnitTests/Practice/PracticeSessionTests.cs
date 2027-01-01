using EnglishSprint.Domain.Exceptions;
using EnglishSprint.Domain.Practice;
using EnglishSprint.Domain.Questions;
using EnglishSprint.Domain.UnitTests.Questions;
using FluentAssertions;

namespace EnglishSprint.Domain.UnitTests.Practice;

public sealed class PracticeSessionTests
{
    [Fact]
    public void Start_WhenTheFixturePoolChanges_PreservesTheFullLeastSeenSnapshotAndPinnedVersion()
    {
        var first = QuestionFixtures.Choice(1, 1001);
        var pool = Enumerable.Range(2, 200)
            .Select(id => QuestionFixtures.Validate(QuestionFixtures.Choice(id, 1000 + id)))
            .Prepend(QuestionFixtures.Validate(first))
            .ToList();
        // Nonmatching candidates include duplicate identifiers and a negative exposure.
        pool.Add(QuestionFixtures.Validate(QuestionFixtures.Fill(2, 1002)));
        pool.Add(QuestionFixtures.Validate(QuestionFixtures.Order(300, 1300)));
        var exposures = Enumerable.Range(2, 200).ToDictionary(id => (long)id, id => id <= 50 ? 3 : 8);
        exposures[300] = -1;
        var session = PracticeSession.Start(3, pool, exposures, new Random(19));
        var sameSeed = PracticeSession.Start(3, pool, exposures, new Random(19));
        var anotherSeed = PracticeSession.Start(3, pool, exposures, new Random(29));
        var originalExposures = new Dictionary<long, int>(exposures);

        pool[0] = QuestionFixtures.Validate(first with
        {
            VersionId = 2001,
            VersionNumber = 2,
            Prompt = "Which word means a span over water?",
            Options = first.Options!.Reverse().ToArray(),
            CorrectOptionId = 42,
        });
        pool.RemoveAt(200);
        pool.Add(QuestionFixtures.Validate(QuestionFixtures.Choice(202, 1202)));
        exposures[1] = 12;
        var changed = PracticeSession.Start(3, pool, exposures, new Random(19));

        session.Grade.Should().Be(3);
        session.Progress.Total.Should().Be(201);
        var pinned = session.DeliverCurrent().Value!.Item.Question.Should().BeOfType<LearnerChoiceQuestion>().Which;
        pinned.VersionId.Should().Be(1001);
        pinned.Prompt.Should().Be(first.Prompt);
        pinned.Options.Should().Equal(first.Options!);
        session.SaveDraft(1, 0, new OptionQuestionResponse(QuestionKind.Choice, 17)).Outcome.Should().Be(PracticeOutcome.Success);
        session.Confirm(1, 1).Value!.CanonicalAnswerDisplay.Should().Be("Apple");

        var originalOrder = Traverse(session, firstItemProcessed: true);
        originalOrder.Select(item => item.QuestionId).Should().BeEquivalentTo(Enumerable.Range(1, 201).Select(id => (long)id));
        originalOrder.Select(item => originalExposures.GetValueOrDefault(item.QuestionId)).Should().BeInAscendingOrder();
        Traverse(sameSeed).Should().Equal(originalOrder);
        Traverse(anotherSeed).Should().NotEqual(originalOrder);

        var changedOrder = Traverse(changed);
        changedOrder[0].QuestionId.Should().Be(202);
        changedOrder[^1].VersionId.Should().Be(2001);
        changedOrder.Select(item => item.QuestionId).Should().NotContain(201);
        var replacement = changed.Review(201)!.Question.Should().BeOfType<LearnerChoiceQuestion>().Which;
        replacement.Options.Should().Equal(first.Options!.Reverse());
    }

    [Theory]
    [InlineData(2, 3, 1, 1001, 0, "PRACTICE_GRADE_UNSUPPORTED")]
    [InlineData(5, 4, 1, 1001, 0, "PRACTICE_POOL_EMPTY")]
    [InlineData(3, 3, 1, 1002, 0, "PRACTICE_QUESTION_DUPLICATE")]
    [InlineData(3, 3, 2, 1001, 0, "PRACTICE_VERSION_DUPLICATE")]
    [InlineData(3, 4, 2, 1002, -1, "PRACTICE_EXPOSURE_NEGATIVE")]
    public void Start_WhenFixtureInputsAreInvalid_RejectsTheSession(
        int grade, int secondGrade, long secondId, long secondVersion, int exposure, string code)
    {
        QuestionVersion[] pool =
        [
            QuestionFixtures.Validate(QuestionFixtures.Choice(1, 1001)),
            QuestionFixtures.Validate(QuestionFixtures.Choice(secondId, secondVersion, secondGrade)),
        ];

        var start = () => PracticeSession.Start(grade, pool, new Dictionary<long, int> { [1] = exposure }, new Random(0));

        start.Should().Throw<BusinessRuleValidationException>().Which.Code.Should().Be(code);
    }

    [Fact]
    public void DeliverCurrent_WhenNavigationIsReplayed_RequiresExplicitDeliveryAndProcessingAtEachOrdinal()
    {
        var session = Start(QuestionFixtures.Choice(), QuestionFixtures.Listen());

        session.CurrentOrdinal.Should().Be(1);
        session.State.Should().Be(PracticeSessionState.InProgress);
        session.Review(0).Should().BeNull();
        session.Review(1).Should().BeNull();
        session.Review(2).Should().BeNull();
        session.Review(3).Should().BeNull();
        session.SaveDraft(0, 0, null).Outcome.Should().Be(PracticeOutcome.InvalidOrdinal);
        session.Confirm(3, 0).Outcome.Should().Be(PracticeOutcome.InvalidOrdinal);
        session.SaveDraft(1, 0, null).Outcome.Should().Be(PracticeOutcome.UndeliveredItem);
        session.Confirm(1, 0).Outcome.Should().Be(PracticeOutcome.UndeliveredItem);
        session.Skip(1, 0).Should().Be(PracticeOutcome.UndeliveredItem);
        session.Advance(1).Should().Be(PracticeOutcome.UnprocessedItem);
        session.SaveDraft(2, 0, null).Outcome.Should().Be(PracticeOutcome.NonCurrentItem);
        session.Confirm(2, 0).Outcome.Should().Be(PracticeOutcome.NonCurrentItem);
        session.Skip(2, 0).Should().Be(PracticeOutcome.NonCurrentItem);

        var first = session.DeliverCurrent().Value!;
        first.FirstDelivery.Should().BeTrue();
        first.Item.Ordinal.Should().Be(1);
        first.Item.State.Should().Be(PracticeItemState.Presented);
        first.Item.Revision.Should().Be(0);
        first.Item.Response.Should().BeNull();
        first.Item.Confirmation.Should().BeNull();
        var repeat = session.DeliverCurrent().Value!;
        repeat.FirstDelivery.Should().BeFalse();
        repeat.Item.Should().BeEquivalentTo(first.Item);
        session.Review(1).Should().BeEquivalentTo(first.Item);
        session.CurrentOrdinal.Should().Be(1);
        session.Progress.Unanswered.Should().Be(2);
        session.Advance(1).Should().Be(PracticeOutcome.UnprocessedItem);

        session.Skip(1, 0).Should().Be(PracticeOutcome.Success);
        session.Advance(1).Should().Be(PracticeOutcome.Success);
        session.Advance(1).Should().Be(PracticeOutcome.NonCurrentItem);
        session.Advance(2).Should().Be(PracticeOutcome.UnprocessedItem);
        session.CurrentOrdinal.Should().Be(2);
        session.Review(2).Should().BeNull();
        session.SaveDraft(2, 0, null).Outcome.Should().Be(PracticeOutcome.UndeliveredItem);
        session.Review(1)!.State.Should().Be(PracticeItemState.Skipped);
        session.DeliverCurrent().Value!.FirstDelivery.Should().BeTrue();
        session.DeliverCurrent().Value!.FirstDelivery.Should().BeFalse();
        session.Skip(2, 0).Should().Be(PracticeOutcome.Success);
        session.Advance(2).Should().Be(PracticeOutcome.FinalOrdinal);
        session.CurrentOrdinal.Should().Be(2);
        session.State.Should().Be(PracticeSessionState.InProgress);
    }

    [Theory]
    [InlineData(QuestionKind.Choice, 17, 42)]
    [InlineData(QuestionKind.Listen, 19, 63)]
    public void SaveDraft_WhenAnOptionIsEditedOrCleared_RequiresTheSameKindAKnownOptionAndCurrentRevision(
        QuestionKind kind, int firstOption, int secondOption)
    {
        var session = Start(kind == QuestionKind.Choice ? QuestionFixtures.Choice() : QuestionFixtures.Listen());
        session.DeliverCurrent();
        var first = new OptionQuestionResponse(kind, firstOption);
        var second = new OptionQuestionResponse(kind, secondOption);
        var wrongKind = kind == QuestionKind.Choice ? QuestionKind.Listen : QuestionKind.Choice;

        session.SaveDraft(1, 0, first).Value.Should().BeEquivalentTo(new PracticeDraft(1, first));
        session.SaveDraft(1, 1, new OptionQuestionResponse(wrongKind, firstOption)).Outcome.Should().Be(PracticeOutcome.InvalidDraft);
        session.SaveDraft(1, 1, new OptionQuestionResponse(kind, 999)).Outcome.Should().Be(PracticeOutcome.InvalidDraft);
        session.SaveDraft(1, 0, second).Outcome.Should().Be(PracticeOutcome.StaleRevision);
        session.Skip(1, 0).Should().Be(PracticeOutcome.StaleRevision);
        session.Confirm(1, 0).Outcome.Should().Be(PracticeOutcome.StaleRevision);
        session.Review(1)!.Revision.Should().Be(1);
        session.Review(1)!.Response.Should().BeEquivalentTo(first);
        session.SaveDraft(1, 1, second).Value.Should().BeEquivalentTo(new PracticeDraft(2, second));
        var clear = session.SaveDraft(1, 2, null);
        clear.Value.Should().BeEquivalentTo(new PracticeDraft(3, null));
        var emptyConfirmation = session.Confirm(1, 3);
        emptyConfirmation.Outcome.Should().Be(PracticeOutcome.MalformedConfirmation);
        emptyConfirmation.Value.Should().BeNull();
        var cleared = session.Review(1)!;
        cleared.State.Should().Be(PracticeItemState.Presented);
        cleared.Revision.Should().Be(3);
        cleared.Response.Should().BeNull();
        cleared.Confirmation.Should().BeNull();
        session.SaveDraft(1, 3, first).Value!.Revision.Should().Be(4);
        session.Progress.Unanswered.Should().Be(1);
    }

    [Fact]
    public void SaveDraft_WhenFillContainsWhitespace_AcknowledgesTheOriginalTextAndAllowsRevisionAfterMalformedConfirm()
    {
        var session = Start(QuestionFixtures.Fill());
        session.DeliverCurrent();

        var blank = session.SaveDraft(1, 0, new FillQuestionResponse(" \t "));
        blank.Value!.Revision.Should().Be(1);
        blank.Value.Response.Should().BeOfType<FillQuestionResponse>().Which.Text.Should().Be(" \t ");
        var malformed = session.Confirm(1, 1);
        malformed.Outcome.Should().Be(PracticeOutcome.MalformedConfirmation);
        malformed.Value.Should().BeNull();
        var retained = session.Review(1)!;
        retained.State.Should().Be(PracticeItemState.Draft);
        retained.Revision.Should().Be(1);
        retained.Response.Should().BeOfType<FillQuestionResponse>().Which.Text.Should().Be(" \t ");
        retained.Confirmation.Should().BeNull();

        var partial = session.SaveDraft(1, 1, new FillQuestionResponse("  col "));
        partial.Value!.Revision.Should().Be(2);
        partial.Value.Response.Should().BeOfType<FillQuestionResponse>().Which.Text.Should().Be("  col ");
        session.SaveDraft(1, 2, null).Value.Should().BeEquivalentTo(new PracticeDraft(3, null));
        session.Progress.Unanswered.Should().Be(1);
    }

    [Fact]
    public void SaveDraft_WhenAnOrderIsIncomplete_RejectsInvalidTokensAndAllowsCompletionAfterMalformedConfirm()
    {
        var session = Start(QuestionFixtures.Order());
        session.DeliverCurrent();

        session.SaveDraft(1, 0, new OrderQuestionResponse([31, 999])).Outcome.Should().Be(PracticeOutcome.InvalidDraft);
        session.SaveDraft(1, 0, new OrderQuestionResponse([31, 31])).Outcome.Should().Be(PracticeOutcome.InvalidDraft);
        int[] partialIds = [31, 92];
        var partial = session.SaveDraft(1, 0, new OrderQuestionResponse(partialIds));
        partialIds[0] = 999;
        partial.Value!.Revision.Should().Be(1);
        partial.Value.Response.Should().BeOfType<OrderQuestionResponse>().Which.TokenIds.Should().Equal(31, 92);
        var malformed = session.Confirm(1, 1);
        malformed.Outcome.Should().Be(PracticeOutcome.MalformedConfirmation);
        malformed.Value.Should().BeNull();
        session.Review(1)!.Response.Should().BeEquivalentTo(partial.Value.Response);
        session.Review(1)!.Confirmation.Should().BeNull();
        session.Progress.Unanswered.Should().Be(1);

        session.SaveDraft(1, 1, new OrderQuestionResponse([31, 92, 47, 18])).Value!.Revision.Should().Be(2);
        session.Confirm(1, 2).Value!.IsCorrect.Should().BeTrue();
    }

    [Theory]
    [InlineData(OrderJoiner.Empty, "SEES")]
    [InlineData(OrderJoiner.Space, "S E E S")]
    public void Confirm_WhenAnEquivalentReorderedResponseIsCorrect_UsesThePinnedJoinerForFeedback(OrderJoiner joiner, string answer)
    {
        var input = QuestionFixtures.Order() with { Joiner = joiner };
        var session = Start(input);
        var order = session.DeliverCurrent().Value!.Item.Question.Should().BeOfType<LearnerOrderQuestion>().Which;
        order.Tokens.Should().Equal(input.Tokens!);
        order.Joiner.Should().Be(joiner);
        session.SaveDraft(1, 0, new OrderQuestionResponse([31, 92, 47, 18]));

        var result = session.Confirm(1, 1);

        result.Outcome.Should().Be(PracticeOutcome.Success);
        result.Value.Should().BeEquivalentTo(new PracticeConfirmation(1, true, answer, input.ExplanationVi!));
    }

    [Fact]
    public void Confirm_WhenListeningFeedbackIsRevealed_ExposesOnlyTheLearnerViewAndCanonicalFeedback()
    {
        var input = QuestionFixtures.Listen() with { ExplanationVi = "Đáp án là con chó." };
        var session = Start(input);
        var delivered = session.DeliverCurrent().Value!;
        var deliveredItem = delivered.Item;
        var listen = deliveredItem.Question.Should().BeOfType<LearnerListenQuestion>().Which;
        listen.Prompt.Should().Be(input.Prompt);
        listen.Options.Should().Equal(input.Options!);
        listen.MediaReference.Should().Be(input.MediaReference!.Value);
        AssertPublicFields(delivered, "Item", "FirstDelivery");
        AssertPublicFields(deliveredItem, "Ordinal", "Question", "State", "Revision", "Response", "Confirmation");
        AssertPublicFields(listen, "QuestionId", "VersionId", "Kind", "Prompt", "Options", "MediaReference");
        deliveredItem.Confirmation.Should().BeNull();

        var draft = new OptionQuestionResponse(QuestionKind.Listen, 19);
        var acknowledgement = session.SaveDraft(1, 0, draft).Value!;
        AssertPublicFields(acknowledgement, "Revision", "Response");
        var beforeConfirm = session.Review(1)!;
        beforeConfirm.Response.Should().BeEquivalentTo(draft);
        beforeConfirm.Confirmation.Should().BeNull();
        var confirmation = session.Confirm(1, 1).Value!;

        AssertPublicFields(confirmation, "Revision", "IsCorrect", "CanonicalAnswerDisplay", "ExplanationVi");
        confirmation.Should().BeEquivalentTo(new PracticeConfirmation(1, true, "Dog", input.ExplanationVi!));
        var reviewed = session.Review(1)!;
        reviewed.Question.Should().BeEquivalentTo(listen);
        reviewed.Confirmation.Should().Be(confirmation);
        reviewed.ToString().Should().NotContain(input.Transcript!);
        session.DeliverCurrent().Value!.FirstDelivery.Should().BeFalse();
    }

    [Fact]
    public void Confirm_WhenTheLatestDraftIsWrong_LocksAnIncorrectResultAndReplaysItAtTheOriginalRevision()
    {
        var input = QuestionFixtures.Choice() with { ExplanationVi = "Quả táo là một loại trái cây." };
        var session = Start(input, QuestionFixtures.Listen());
        session.DeliverCurrent();
        session.SaveDraft(1, 0, new OptionQuestionResponse(QuestionKind.Choice, 17));
        session.SaveDraft(1, 1, new OptionQuestionResponse(QuestionKind.Choice, 42));

        var confirmed = session.Confirm(1, 2);

        confirmed.Outcome.Should().Be(PracticeOutcome.Success);
        confirmed.Value.Should().BeEquivalentTo(new PracticeConfirmation(2, false, "Apple", input.ExplanationVi!));
        session.Review(1)!.State.Should().Be(PracticeItemState.Confirmed);
        session.Review(1)!.Confirmation.Should().Be(confirmed.Value);
        session.Confirm(1, 2).Should().Be(confirmed);
        session.Confirm(1, 1).Outcome.Should().Be(PracticeOutcome.StaleRevision);
        session.SaveDraft(1, 2, null).Outcome.Should().Be(PracticeOutcome.LockedItem);
        session.Skip(1, 2).Should().Be(PracticeOutcome.LockedItem);
        var progress = session.Progress;
        AssertProgress(progress, correct: 0, incorrect: 1, skipped: 0, unanswered: 1, accuracy: 0m);

        session.Advance(1).Should().Be(PracticeOutcome.Success);
        session.Confirm(1, 2).Should().Be(confirmed);
        session.Pause().Should().Be(PracticeOutcome.Success);
        session.Confirm(1, 2).Should().Be(confirmed);
        session.Finish().State.Should().Be(PracticeSessionState.Abandoned);
        session.Confirm(1, 2).Should().Be(confirmed);
        session.Confirm(1, 3).Value.Should().BeNull();
        session.Review(1)!.Confirmation.Should().Be(confirmed.Value);
        session.Review(2).Should().BeNull();
        session.Progress.Should().Be(progress);
        session.CurrentOrdinal.Should().Be(2);
    }

    [Fact]
    public void Skip_WhenTheItemHasADraft_KeepsItReadOnlyWithoutScoringOrDisclosingFeedback()
    {
        var session = Start(QuestionFixtures.Choice(), QuestionFixtures.Listen());
        session.DeliverCurrent();
        var draft = new OptionQuestionResponse(QuestionKind.Choice, 17);
        session.SaveDraft(1, 0, draft);

        session.Skip(1, 1).Should().Be(PracticeOutcome.Success);
        session.Skip(1, 1).Should().Be(PracticeOutcome.Success);
        session.Skip(1, 0).Should().Be(PracticeOutcome.StaleRevision);
        session.SaveDraft(1, 1, null).Outcome.Should().Be(PracticeOutcome.LockedItem);
        session.Confirm(1, 1).Value.Should().BeNull();

        var skipped = session.Review(1)!;
        skipped.State.Should().Be(PracticeItemState.Skipped);
        skipped.Revision.Should().Be(1);
        skipped.Response.Should().BeEquivalentTo(draft);
        skipped.Confirmation.Should().BeNull();
        AssertProgress(session.Progress, correct: 0, incorrect: 0, skipped: 1, unanswered: 1, accuracy: null);
        session.Pause();
        session.Skip(1, 1).Should().Be(PracticeOutcome.SessionUnavailable);
        session.Resume();
        session.Advance(1).Should().Be(PracticeOutcome.Success);
        session.Skip(1, 1).Should().Be(PracticeOutcome.NonCurrentItem);
        session.Review(1).Should().BeEquivalentTo(skipped);
        var summary = session.Finish();
        summary.State.Should().Be(PracticeSessionState.Abandoned);
        AssertProgress(summary.Progress, correct: 0, incorrect: 0, skipped: 1, unanswered: 1, accuracy: null);
    }

    [Theory]
    [InlineData(true, PracticeSessionState.Completed)]
    [InlineData(false, PracticeSessionState.Abandoned)]
    public void Finish_WhenResumingOrEndingAPausedSession_PreservesAcknowledgementsAndUsesConfirmedOnlyAccuracy(
        bool processFinalItem, PracticeSessionState expectedState)
    {
        var input = QuestionFixtures.Fill(grade: 3) with { ExplanationVi = "Đây là tên của một màu sắc." };
        var session = Start(input, QuestionFixtures.Choice(), QuestionFixtures.Listen());
        session.DeliverCurrent();
        session.SaveDraft(1, 0, new FillQuestionResponse("colour"));
        var alias = session.Confirm(1, 1);
        alias.Value.Should().BeEquivalentTo(new PracticeConfirmation(1, true, "color", input.ExplanationVi!));
        session.Advance(1);
        session.DeliverCurrent();
        session.SaveDraft(2, 0, new OptionQuestionResponse(QuestionKind.Choice, 42));
        var incorrect = session.Confirm(2, 1);
        incorrect.Value!.IsCorrect.Should().BeFalse();
        session.Advance(2);
        session.DeliverCurrent();
        session.SaveDraft(3, 0, new OptionQuestionResponse(QuestionKind.Listen, 19));
        var pending = session.Review(3)!;
        AssertProgress(session.Progress, correct: 1, incorrect: 1, skipped: 0, unanswered: 1, accuracy: 0.5m);

        session.Pause().Should().Be(PracticeOutcome.Success);
        session.Pause().Should().Be(PracticeOutcome.Success);
        session.State.Should().Be(PracticeSessionState.Paused);
        session.DeliverCurrent().Outcome.Should().Be(PracticeOutcome.SessionUnavailable);
        session.SaveDraft(3, 1, null).Outcome.Should().Be(PracticeOutcome.SessionUnavailable);
        session.Confirm(3, 1).Outcome.Should().Be(PracticeOutcome.SessionUnavailable);
        session.Skip(3, 1).Should().Be(PracticeOutcome.SessionUnavailable);
        session.Advance(3).Should().Be(PracticeOutcome.SessionUnavailable);
        session.Review(3).Should().BeEquivalentTo(pending);
        session.Review(1)!.Confirmation.Should().Be(alias.Value);
        session.Confirm(2, 1).Should().Be(incorrect);
        session.CurrentOrdinal.Should().Be(3);

        session.Resume().Should().Be(PracticeOutcome.Success);
        session.Resume().Should().Be(PracticeOutcome.Success);
        session.State.Should().Be(PracticeSessionState.InProgress);
        session.DeliverCurrent().Value!.FirstDelivery.Should().BeFalse();
        session.Review(3).Should().BeEquivalentTo(pending);
        if (processFinalItem)
        {
            session.Skip(3, 1).Should().Be(PracticeOutcome.Success);
            session.State.Should().Be(PracticeSessionState.InProgress);
        }
        else
        {
            session.Pause().Should().Be(PracticeOutcome.Success);
        }

        var summary = session.Finish();

        summary.State.Should().Be(expectedState);
        session.State.Should().Be(expectedState);
        AssertProgress(summary.Progress, correct: 1, incorrect: 1,
            skipped: processFinalItem ? 1 : 0, unanswered: processFinalItem ? 0 : 1, accuracy: 0.5m);
        session.Finish().Should().Be(summary);
        session.Pause().Should().Be(PracticeOutcome.SessionUnavailable);
        session.Resume().Should().Be(PracticeOutcome.SessionUnavailable);
        session.DeliverCurrent().Outcome.Should().Be(PracticeOutcome.SessionUnavailable);
        session.SaveDraft(3, 1, null).Outcome.Should().Be(PracticeOutcome.SessionUnavailable);
        session.Confirm(3, 1).Outcome.Should().Be(PracticeOutcome.SessionUnavailable);
        session.Skip(3, 1).Should().Be(PracticeOutcome.SessionUnavailable);
        session.Advance(3).Should().Be(PracticeOutcome.SessionUnavailable);
        session.Review(3)!.Response.Should().BeEquivalentTo(pending.Response);
        session.Review(3)!.Confirmation.Should().BeNull();
        session.Confirm(1, 1).Should().Be(alias);
        session.Review(2)!.Confirmation.Should().Be(incorrect.Value);
        session.Progress.Should().Be(summary.Progress);
    }

    private static PracticeSession Start(params QuestionVersionInput[] inputs)
    {
        var pool = inputs.Select(QuestionFixtures.Validate).ToArray();
        var exposures = pool.Select((version, index) => (version.QuestionId, index)).ToDictionary(pair => pair.QuestionId, pair => pair.index);
        return PracticeSession.Start(pool[0].Grade, pool, exposures, new Random(0));
    }

    private static List<(long QuestionId, long VersionId)> Traverse(PracticeSession session, bool firstItemProcessed = false)
    {
        var items = new List<(long QuestionId, long VersionId)>();
        var total = session.Progress.Total;
        for (var ordinal = 1; ordinal <= total; ordinal++)
        {
            var item = session.DeliverCurrent().Value!.Item;
            item.Ordinal.Should().Be(ordinal);
            items.Add((item.Question.QuestionId, item.Question.VersionId));
            if (ordinal != 1 || !firstItemProcessed)
                session.Skip(ordinal, item.Revision).Should().Be(PracticeOutcome.Success);
            if (ordinal < total)
                session.Advance(ordinal).Should().Be(PracticeOutcome.Success);
        }

        return items;
    }

    private static void AssertPublicFields(object instance, params string[] fields) =>
        instance.GetType().GetProperties().Select(property => property.Name).Should().BeEquivalentTo(fields);

    private static void AssertProgress(PracticeProgress progress, int correct, int incorrect, int skipped, int unanswered, decimal? accuracy)
    {
        progress.Total.Should().Be(correct + incorrect + skipped + unanswered);
        progress.Correct.Should().Be(correct);
        progress.Incorrect.Should().Be(incorrect);
        progress.Skipped.Should().Be(skipped);
        progress.Unanswered.Should().Be(unanswered);
        progress.Processed.Should().Be(correct + incorrect + skipped);
        progress.Accuracy.Should().Be(accuracy);
    }
}
