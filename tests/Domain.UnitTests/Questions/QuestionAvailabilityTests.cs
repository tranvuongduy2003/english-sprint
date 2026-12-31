using EnglishSprint.Domain.Exceptions;
using EnglishSprint.Domain.Questions;
using FluentAssertions;

namespace EnglishSprint.Domain.UnitTests.Questions;

public sealed class QuestionAvailabilityTests
{
    private static readonly QuestionCandidate[] MixedGrades =
    [
        new(1, 3, QuestionKind.Choice),
        new(1, 3, QuestionKind.Choice),
        new(2, 3, QuestionKind.Listen),
        new(3, 4, QuestionKind.Fill),
        new(3, 4, QuestionKind.Fill),
        new(4, 5, QuestionKind.Order),
        new(5, 3, QuestionKind.Order),
    ];

    [Theory]
    [InlineData(3, 0)]
    [InlineData(5, 2)]
    public void Check_WhenTotalIsRequested_CountsEachEligibleIdOnceWithinTheGrade(
        int total, int expectedShortfall)
    {
        var result = QuestionAvailability.Check(3, total, MixedGrades);

        result.Grade.Should().Be(3);
        result.Available.Should().Be(3);
        result.Required.Should().Be(total);
        result.Shortfall.Should().Be(expectedShortfall);
        result.TypeShortages.Should().BeEmpty();
    }

    [Fact]
    public void Check_WhenNoEligibleReferencesExist_ReportsTheWholeRequirementAsShort()
    {
        var result = QuestionAvailability.Check(4, 2, []);

        result.Grade.Should().Be(4);
        result.Available.Should().Be(0);
        result.Required.Should().Be(2);
        result.Shortfall.Should().Be(2);
        result.TypeShortages.Should().BeEmpty();
    }

    [Fact]
    public void Check_WhenFixedMixIsShortDespiteSufficientTotal_ReportsOnlyShortTypesInKindOrder()
    {
        var quotas = new Dictionary<QuestionKind, int>
        {
            [QuestionKind.Fill] = 1,
            [QuestionKind.Choice] = 2,
            [QuestionKind.Order] = 0,
        };

        var result = QuestionAvailability.Check(3, 3, MixedGrades, quotas);

        result.Grade.Should().Be(3);
        result.Available.Should().Be(3);
        result.Required.Should().Be(3);
        result.Shortfall.Should().Be(0);
        result.TypeShortages.Should().BeEquivalentTo(new QuestionTypeShortage[]
        {
            new(QuestionKind.Choice, 1, 2, 1),
            new(QuestionKind.Fill, 0, 1, 1),
        }, options => options.WithStrictOrdering());
    }

    [Fact]
    public void Check_WhenBothTotalAndTypeSupplyAreShort_ReturnsEachShortfall()
    {
        var quotas = new Dictionary<QuestionKind, int> { [QuestionKind.Order] = 2 };

        var result = QuestionAvailability.Check(5, 2, MixedGrades, quotas);

        result.Grade.Should().Be(5);
        result.Available.Should().Be(1);
        result.Required.Should().Be(2);
        result.Shortfall.Should().Be(1);
        result.TypeShortages.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new QuestionTypeShortage(QuestionKind.Order, 1, 2, 1));
    }

    [Fact]
    public void Check_WhenFixedMixHasExactlyEnoughSupply_ReportsNoShortage()
    {
        var quotas = new Dictionary<QuestionKind, int>
        {
            [QuestionKind.Choice] = 1,
            [QuestionKind.Listen] = 1,
            [QuestionKind.Order] = 1,
        };

        var result = QuestionAvailability.Check(3, 3, MixedGrades, quotas);

        result.Shortfall.Should().Be(0);
        result.TypeShortages.Should().BeEmpty();
    }

    [Theory]
    [InlineData(2, 1, "QUESTION_AVAILABILITY_GRADE_INVALID")]
    [InlineData(6, 1, "QUESTION_AVAILABILITY_GRADE_INVALID")]
    [InlineData(3, 0, "QUESTION_AVAILABILITY_TOTAL_INVALID")]
    [InlineData(3, -1, "QUESTION_AVAILABILITY_TOTAL_INVALID")]
    public void Check_WhenGradeOrTotalIsInvalid_RejectsTheRequest(int grade, int total, string code)
    {
        var check = () => QuestionAvailability.Check(grade, total, MixedGrades);

        check.Should().Throw<BusinessRuleValidationException>().Which.Code.Should().Be(code);
    }

    [Theory]
    [InlineData(QuestionKind.Fill, -1, 2)]
    [InlineData(QuestionKind.Unspecified, 1, 0)]
    [InlineData(QuestionKind.Fill, 0, 0)]
    public void Check_WhenQuotaKindValueOrSumIsInvalid_RejectsTheRequest(
        QuestionKind kind, int requested, int listenCount)
    {
        var quotas = new Dictionary<QuestionKind, int>
        {
            [kind] = requested,
            [QuestionKind.Listen] = listenCount,
        };

        var check = () => QuestionAvailability.Check(3, 1, MixedGrades, quotas);

        check.Should().Throw<BusinessRuleValidationException>()
            .Which.Code.Should().Be("QUESTION_AVAILABILITY_QUOTAS_INVALID");
    }

    [Fact]
    public void Check_WhenSumWouldWrapToTheRequestedTotalAsAnInt_RejectsTheQuotas()
    {
        var quotas = new Dictionary<QuestionKind, int>
        {
            [QuestionKind.Choice] = int.MaxValue,
            [QuestionKind.Fill] = int.MaxValue,
            [QuestionKind.Order] = 3,
        };

        var check = () => QuestionAvailability.Check(3, 1, MixedGrades, quotas);

        check.Should().Throw<BusinessRuleValidationException>()
            .Which.Code.Should().Be("QUESTION_AVAILABILITY_QUOTAS_INVALID");
    }

    [Theory]
    [InlineData(5, QuestionKind.Fill)]
    [InlineData(4, QuestionKind.Order)]
    public void Check_WhenDuplicateIdConflictsOutsideTheRequestedGrade_RejectsTheCandidateSet(
        int conflictingGrade, QuestionKind conflictingKind)
    {
        QuestionCandidate[] candidates = [.. MixedGrades, new(3, conflictingGrade, conflictingKind)];
        var check = () => QuestionAvailability.Check(3, 1, candidates);

        check.Should().Throw<BusinessRuleValidationException>()
            .Which.Code.Should().Be("QUESTION_AVAILABILITY_CANDIDATE_CONFLICT");
    }

    [Theory]
    [InlineData(0, 3, QuestionKind.Choice)]
    [InlineData(1, 6, QuestionKind.Choice)]
    [InlineData(1, 3, QuestionKind.Unspecified)]
    public void Check_WhenCandidateIdentityOrClassificationIsInvalid_RejectsTheCandidate(
        long id, int grade, QuestionKind kind)
    {
        var check = () => QuestionAvailability.Check(3, 1, [new(id, grade, kind)]);

        check.Should().Throw<BusinessRuleValidationException>()
            .Which.Code.Should().Be("QUESTION_AVAILABILITY_CANDIDATE_INVALID");
    }
}
