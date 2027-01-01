using System.Text.Json;
using EnglishSprint.Domain.Questions;
using FluentAssertions;

namespace EnglishSprint.Domain.UnitTests.Questions;

public sealed class LearnerQuestionTests
{
    [Fact]
    public void ToLearnerQuestion_WhenChoiceOptionsAreReordered_PreservesPresentationAndWithholdsTheKey()
    {
        var input = QuestionFixtures.Choice();
        input = input with
        {
            Prompt = "Which word names a fruit? <b>Choose one.</b>",
            Options = input.Options!.Reverse().ToArray(),
        };

        var learnerQuestion = QuestionFixtures.Validate(input).ToLearnerQuestion();

        var payload = AssertLearnerShape(learnerQuestion, input, "Options");
        AssertElements(payload.GetProperty("Options"), "Label",
            input.Options!.Select(option => (option.Id, option.Label)));
    }

    [Fact]
    public void ToLearnerQuestion_WhenFillHasACanonicalAnswerAndAlias_ExposesOnlyCommonFields()
    {
        var input = QuestionFixtures.Fill();

        var learnerQuestion = QuestionFixtures.Validate(input).ToLearnerQuestion();

        AssertLearnerShape(learnerQuestion, input);
    }

    [Fact]
    public void ToLearnerQuestion_WhenOrderHasRepeatedTokens_PreservesPresentationOrderAndJoiner()
    {
        var input = QuestionFixtures.Order() with { Joiner = OrderJoiner.Space };

        var learnerQuestion = QuestionFixtures.Validate(input).ToLearnerQuestion();

        var payload = AssertLearnerShape(learnerQuestion, input, "Tokens", "Joiner");
        payload.GetProperty("Joiner").GetInt32().Should().Be((int)OrderJoiner.Space);
        AssertElements(payload.GetProperty("Tokens"), "Value",
            input.Tokens!.Select(token => (token.Id, token.Value)));
    }

    [Fact]
    public void ToLearnerQuestion_WhenListeningHasATranscript_ExposesOnlyOptionsAndOpaqueMediaReference()
    {
        var input = QuestionFixtures.Listen();

        var learnerQuestion = QuestionFixtures.Validate(input).ToLearnerQuestion();

        var payload = AssertLearnerShape(learnerQuestion, input, "Options", "MediaReference");
        payload.GetProperty("MediaReference").GetInt64().Should().Be(input.MediaReference!.Value);
        AssertElements(payload.GetProperty("Options"), "Label",
            input.Options!.Select(option => (option.Id, option.Label)));
        learnerQuestion.ToString().Should().NotContain(input.Transcript!);
    }

    private static JsonElement AssertLearnerShape(
        LearnerQuestion learnerQuestion, QuestionVersionInput input, params string[] extraFields)
    {
        string[] expectedFields = ["QuestionId", "VersionId", "Kind", "Prompt", .. extraFields];
        var learnerType = learnerQuestion.GetType();
        learnerType.GetProperties().Select(property => property.Name).Should().BeEquivalentTo(expectedFields);

        // Serialize the runtime type so assertions also detect an extra field introduced by a subtype.
        var payload = JsonSerializer.SerializeToElement(learnerQuestion, learnerType);
        payload.EnumerateObject().Select(property => property.Name).Should().BeEquivalentTo(expectedFields);
        payload.GetProperty("QuestionId").GetInt64().Should().Be(input.QuestionId!.Value);
        payload.GetProperty("VersionId").GetInt64().Should().Be(input.VersionId!.Value);
        payload.GetProperty("Kind").GetInt32().Should().Be((int)input.Kind);
        payload.GetProperty("Prompt").GetString().Should().Be(input.Prompt);
        return payload;
    }

    private static void AssertElements(
        JsonElement elements, string textProperty, IEnumerable<(int Id, string Text)> expected)
    {
        var items = elements.EnumerateArray().ToArray();
        foreach (var item in items)
        {
            item.EnumerateObject().Select(property => property.Name)
                .Should().BeEquivalentTo(new[] { "Id", textProperty });
        }

        items.Select(item => (item.GetProperty("Id").GetInt32(), item.GetProperty(textProperty).GetString()))
            .Should().Equal(expected.Select(element => (element.Id, (string?)element.Text)));
    }
}
