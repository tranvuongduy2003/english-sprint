using EnglishSprint.Domain.Questions;
using FluentAssertions;

namespace EnglishSprint.Domain.UnitTests.Questions;

public sealed class QuestionScoringTests
{
    [Theory]
    [InlineData(QuestionKind.Choice, 17, 42)]
    [InlineData(QuestionKind.Listen, 19, 63)]
    public void Score_WhenOptionsAreReordered_GradesByStableIdAndDistinguishesUnknownOptions(
        QuestionKind questionKind, int correctOptionId, int wrongOptionId)
    {
        var input = questionKind == QuestionKind.Choice ? QuestionFixtures.Choice() : QuestionFixtures.Listen();
        var version = QuestionFixtures.Validate(input);
        var reordered = QuestionFixtures.Validate(input with { Options = input.Options!.Reverse().ToArray() });
        var correct = new OptionQuestionResponse(questionKind, correctOptionId);
        var wrong = new OptionQuestionResponse(questionKind, wrongOptionId);
        var unknown = new OptionQuestionResponse(questionKind, 999);

        version.Score(correct).Should().Be(QuestionScore.Correct);
        reordered.Score(correct).Should().Be(QuestionScore.Correct);
        reordered.Score(wrong).Should().Be(QuestionScore.Incorrect);
        reordered.Score(unknown).Should().Be(QuestionScore.Malformed);
        reordered.Score(new OptionQuestionResponse(questionKind, 0)).Should().Be(QuestionScore.Malformed);
    }

    [Fact]
    public void Score_WhenResponseIsAbsentOrItsKindDoesNotMatch_ReturnsMalformed()
    {
        var choice = QuestionFixtures.Validate(QuestionFixtures.Choice());
        var listen = QuestionFixtures.Validate(QuestionFixtures.Listen());

        choice.Score(null).Should().Be(QuestionScore.Malformed);
        choice.Score(new FillQuestionResponse("Apple")).Should().Be(QuestionScore.Malformed);
        choice.Score(new OptionQuestionResponse(QuestionKind.Listen, 17)).Should().Be(QuestionScore.Malformed);
        listen.Score(new OptionQuestionResponse(QuestionKind.Choice, 19)).Should().Be(QuestionScore.Malformed);
    }

    [Theory]
    [InlineData("color", QuestionScore.Correct)]
    [InlineData("colour", QuestionScore.Correct)]
    [InlineData("Color", QuestionScore.Incorrect)]
    [InlineData("color.", QuestionScore.Incorrect)]
    [InlineData(" colour ", QuestionScore.Incorrect)]
    [InlineData("colr", QuestionScore.Incorrect)]
    [InlineData(" ", QuestionScore.Malformed)]
    [InlineData(null, QuestionScore.Malformed)]
    public void Score_WhenFillUsesOrdinalFixturePolicy_GradesTheOriginalText(string? text, QuestionScore expected)
    {
        var version = QuestionFixtures.Validate(QuestionFixtures.Fill());

        version.Score(new FillQuestionResponse(text)).Should().Be(expected);
    }

    [Fact]
    public void Score_WhenIdenticalTokensSwapIds_AcceptsTheEquivalentValueSequence()
    {
        var version = QuestionFixtures.Validate(QuestionFixtures.Order());

        version.Score(new OrderQuestionResponse([18, 47, 92, 31])).Should().Be(QuestionScore.Correct);
        version.Score(new OrderQuestionResponse([31, 92, 47, 18])).Should().Be(QuestionScore.Correct);
        version.Score(new OrderQuestionResponse([47, 18, 31, 92])).Should().Be(QuestionScore.Incorrect);
    }

    [Fact]
    public void Score_WhenAnotherPermutationJoinsToTheSameString_RejectsDifferentTokenBoundaries()
    {
        var version = QuestionFixtures.Validate(QuestionFixtures.Order() with
        {
            Tokens = [new(1, "ab"), new(2, "c"), new(3, "a"), new(4, "bc")],
            CanonicalTokenIds = [1, 2, 3, 4],
        });
        // Both permutations produce "abcabc" with the empty joiner.
        var differentBoundaries = new OrderQuestionResponse([3, 4, 1, 2]);

        version.Score(new OrderQuestionResponse([1, 2, 3, 4])).Should().Be(QuestionScore.Correct);
        version.Score(differentBoundaries).Should().Be(QuestionScore.Incorrect);
    }

    [Fact]
    public void Score_WhenOrderResponseOmitsTokensOrUsesInvalidIds_ReturnsMalformed()
    {
        var version = QuestionFixtures.Validate(QuestionFixtures.Order());

        version.Score(new OrderQuestionResponse([18, 47, 92])).Should().Be(QuestionScore.Malformed);
        version.Score(new OrderQuestionResponse([18, 47, 47, 31])).Should().Be(QuestionScore.Malformed);
        version.Score(new OrderQuestionResponse([18, 47, 999, 31])).Should().Be(QuestionScore.Malformed);
        version.Score(new OrderQuestionResponse(null)).Should().Be(QuestionScore.Malformed);
    }

    [Fact]
    public void Score_WhenCallerChangesPrivateInputCollections_GradesAgainstTheValidatedSnapshot()
    {
        string[] aliases = ["colour"];
        int[] key = [18, 47, 92, 31];
        var fill = QuestionFixtures.Validate(QuestionFixtures.Fill() with { Aliases = aliases });
        var order = QuestionFixtures.Validate(QuestionFixtures.Order() with { CanonicalTokenIds = key });

        aliases[0] = "red";
        (key[0], key[1]) = (key[1], key[0]);

        fill.Score(new FillQuestionResponse("colour")).Should().Be(QuestionScore.Correct);
        fill.Score(new FillQuestionResponse("red")).Should().Be(QuestionScore.Incorrect);
        order.Score(new OrderQuestionResponse([18, 47, 92, 31])).Should().Be(QuestionScore.Correct);
        order.Score(new OrderQuestionResponse(key)).Should().Be(QuestionScore.Incorrect);
    }
}
