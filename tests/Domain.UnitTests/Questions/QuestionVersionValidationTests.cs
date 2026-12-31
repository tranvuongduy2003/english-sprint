using EnglishSprint.Domain.Questions;
using FluentAssertions;

namespace EnglishSprint.Domain.UnitTests.Questions;

public sealed class QuestionVersionValidationTests
{
    [Fact]
    public void Validate_WhenAllFourKindsAreWellFormed_PreservesVersionAndElementIdentities()
    {
        QuestionVersionInput[] inputs =
        [
            QuestionFixtures.Choice(),
            QuestionFixtures.Fill(),
            QuestionFixtures.Order(),
            QuestionFixtures.Listen(),
        ];

        var results = inputs.Select(QuestionVersion.Validate).ToArray();

        for (var index = 0; index < inputs.Length; index++)
        {
            var input = inputs[index];
            var result = results[index];
            result.Issues.Should().BeEmpty();
            var version = result.Version.Should().BeOfType<QuestionVersion>().Which;
            version.QuestionId.Should().Be(input.QuestionId!.Value);
            version.VersionId.Should().Be(input.VersionId!.Value);
            version.VersionNumber.Should().Be(input.VersionNumber!.Value);
            version.Grade.Should().Be(input.Grade!.Value);
            version.Kind.Should().Be(input.Kind);
            version.Prompt.Should().Be(input.Prompt);
            version.Options.Should().Equal(input.Options ?? []);
            version.Tokens.Should().Equal(input.Tokens ?? []);
        }
    }

    [Fact]
    public void Validate_WhenCommonFieldsAreInvalid_ReportsEachAffectedField()
    {
        var input = QuestionFixtures.Choice() with
        {
            QuestionId = null,
            VersionId = -1,
            VersionNumber = 0,
            Grade = 6,
            Kind = (QuestionKind)999,
            Prompt = " ",
            ExplanationVi = null,
            SourceKind = "",
            RightsStatus = null,
        };

        var result = QuestionVersion.Validate(input);

        result.Version.Should().BeNull();
        result.Issues.Should().BeEquivalentTo(new QuestionIssue[]
        {
            new("QuestionId", "required"),
            new("VersionId", "invalid"),
            new("VersionNumber", "invalid"),
            new("Grade", "invalid"),
            new("Kind", "invalid"),
            new("Prompt", "required"),
            new("ExplanationVi", "required"),
            new("SourceKind", "required"),
            new("RightsStatus", "required"),
        });
    }

    [Fact]
    public void Validate_WhenChoiceLabelsDifferOnlyInCaseWhitespaceAndNfc_ReportsDuplicateLabel()
    {
        var input = QuestionFixtures.Choice() with
        {
            Options = [new(42, " Café "), new(17, "CAFE\u0301"), new(38, "Book"), new(23, "Window")],
        };

        var result = QuestionVersion.Validate(input);

        result.Version.Should().BeNull();
        result.Issues.Should().Contain(new QuestionIssue("Options[1].Label", "duplicate"));
    }

    [Fact]
    public void Validate_WhenAnOptionLabelHasInvalidUnicode_ReportsTheField()
    {
        var input = QuestionFixtures.Choice() with
        {
            Options = [new(42, "Bridge"), new(17, "\uD800"), new(38, "Book"), new(23, "Window")],
        };

        var result = QuestionVersion.Validate(input);

        result.Version.Should().BeNull();
        result.Issues.Should().ContainSingle()
            .Which.Should().Be(new QuestionIssue("Options[1].Label", "invalid"));
    }

    [Fact]
    public void Validate_WhenOptionCountAndReferencesAreInvalid_RejectsTheChoice()
    {
        var input = QuestionFixtures.Choice() with
        {
            Options = [new(0, "Bridge"), new(38, " "), new(38, "Book")],
            CorrectOptionId = 17,
        };

        var result = QuestionVersion.Validate(input);

        result.Version.Should().BeNull();
        result.Issues.Should().Contain(new QuestionIssue("Options", "invalid_count"));
        result.Issues.Should().Contain(new QuestionIssue("Options[0].Id", "invalid"));
        result.Issues.Should().Contain(new QuestionIssue("Options[1].Label", "required"));
        result.Issues.Should().Contain(new QuestionIssue("Options[2].Id", "duplicate"));
        result.Issues.Should().Contain(new QuestionIssue("CorrectOptionId", "unknown_option"));
    }

    [Fact]
    public void Validate_WhenFillCanonicalAliasAndComparisonAreInvalid_RejectsTheFill()
    {
        var input = QuestionFixtures.Fill() with
        {
            CanonicalAnswer = "",
            Aliases = ["colour", " "],
            FillComparison = (FillComparison)999,
        };

        var result = QuestionVersion.Validate(input);

        result.Version.Should().BeNull();
        result.Issues.Should().BeEquivalentTo(new QuestionIssue[]
        {
            new("CanonicalAnswer", "required"),
            new("Aliases[1]", "required"),
            new("FillComparison", "invalid"),
        });
    }

    [Theory]
    [InlineData(18, 47, 47, 31)]
    [InlineData(18, 47, 92, 999)]
    public void Validate_WhenOrderKeyIsNotAPermutation_RejectsTheOrder(
        int first, int second, int third, int fourth)
    {
        var input = QuestionFixtures.Order() with
        {
            CanonicalTokenIds = [first, second, third, fourth],
        };

        var result = QuestionVersion.Validate(input);

        result.Version.Should().BeNull();
        result.Issues.Should().ContainSingle()
            .Which.Should().Be(new QuestionIssue("CanonicalTokenIds", "invalid_permutation"));
    }

    [Fact]
    public void Validate_WhenTokenDefinitionsAndJoinerAreInvalid_RejectsTheOrder()
    {
        var input = QuestionFixtures.Order() with
        {
            Tokens = [new(0, " "), new(18, "S"), new(18, "E"), new(31, "S")],
            Joiner = (OrderJoiner)999,
        };

        var result = QuestionVersion.Validate(input);

        result.Version.Should().BeNull();
        result.Issues.Should().Contain(new QuestionIssue("Tokens[0].Id", "invalid"));
        result.Issues.Should().Contain(new QuestionIssue("Tokens[0].Value", "required"));
        result.Issues.Should().Contain(new QuestionIssue("Tokens[2].Id", "duplicate"));
        result.Issues.Should().Contain(new QuestionIssue("Joiner", "invalid"));
    }

    [Fact]
    public void Validate_WhenListeningAudioReferenceIsMissing_RejectsTheListeningVersion()
    {
        var input = QuestionFixtures.Listen() with { MediaReference = null };

        var result = QuestionVersion.Validate(input);

        result.Version.Should().BeNull();
        result.Issues.Should().ContainSingle()
            .Which.Should().Be(new QuestionIssue("MediaReference", "required"));
    }

    [Fact]
    public void Validate_WhenCallerMutatesBackingCollections_ValidatedPresentationIsUnchanged()
    {
        var choice = QuestionFixtures.Choice();
        var order = QuestionFixtures.Order();
        var options = choice.Options!.ToArray();
        var tokens = order.Tokens!.ToArray();
        var validatedChoice = QuestionVersion.Validate(choice with { Options = options }).Version!;
        var validatedOrder = QuestionVersion.Validate(order with { Tokens = tokens }).Version!;

        options[0] = new QuestionOption(17, "Changed");
        tokens[0] = new QuestionToken(18, "Changed");

        validatedChoice.Options.Should().Equal(choice.Options);
        validatedOrder.Tokens.Should().Equal(order.Tokens);
        ((validatedChoice.Options as IList<QuestionOption>)?.IsReadOnly ?? true).Should().BeTrue();
        ((validatedOrder.Tokens as IList<QuestionToken>)?.IsReadOnly ?? true).Should().BeTrue();
    }
}
