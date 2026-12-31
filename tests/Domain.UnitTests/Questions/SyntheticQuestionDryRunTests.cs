using System.Text.Json;
using EnglishSprint.Domain.Exceptions;
using EnglishSprint.Domain.Questions;
using FluentAssertions;

namespace EnglishSprint.Domain.UnitTests.Questions;

public sealed class SyntheticQuestionDryRunTests
{
    [Fact]
    public void Reconcile_WhenBatchIsEmpty_ReturnsZeroCountsAndNoOutcomes()
    {
        var report = SyntheticQuestionDryRun.Reconcile("fixture-empty", []);

        report.Revision.Should().Be("fixture-empty");
        report.TotalCount.Should().Be(0);
        report.ValidCount.Should().Be(0);
        report.RejectedCount.Should().Be(0);
        report.Rows.Should().BeEmpty();
        report.GradeTypeTallies.Should().BeEmpty();
    }

    [Fact]
    public void Reconcile_WhenFixtureRevisionIsBlank_RejectsTheBatch()
    {
        var reconcile = () => SyntheticQuestionDryRun.Reconcile(" ", []);

        reconcile.Should().Throw<BusinessRuleValidationException>()
            .Which.Code.Should().Be("QUESTION_REVISION_REQUIRED");
    }

    [Fact]
    public void Reconcile_WhenValidAndInvalidRowsAreMixed_ReconcilesEveryRowDeterministically()
    {
        SyntheticQuestionRow[] rows =
        [
            new(" Fruit-01 ", QuestionFixtures.Choice()),
            new("spelling-02", QuestionFixtures.Fill()),
            new("letters-03", QuestionFixtures.Order()),
            new("audio-04", QuestionFixtures.Listen()),
            new(" repeated ", QuestionFixtures.Choice(105, 205) with { CorrectOptionId = 999 }),
            new("repeated", QuestionFixtures.Fill(105, 206) with { RightsStatus = null }),
            new("audio-07", QuestionFixtures.Listen(107, 205) with { MediaReference = null }),
            new(null, QuestionFixtures.Choice() with { QuestionId = null, VersionId = null }),
            new("bad-grade", QuestionFixtures.Order(109, 209) with { Grade = 7 }),
            new("bad-kind", QuestionFixtures.Fill(110, 210) with { Kind = (QuestionKind)999 }),
            new("fruit-01", QuestionFixtures.Choice(111, 211)),
            new("duplicate-label", QuestionFixtures.Choice(112, 212) with
            {
                Options = [new(42, " Café "), new(17, "CAFE\u0301"), new(38, "Book"), new(23, "Window")],
                ExplanationVi = null,
            }),
        ];

        var first = SyntheticQuestionDryRun.Reconcile("fixture-mixed", rows);
        var second = SyntheticQuestionDryRun.Reconcile("fixture-mixed", rows);

        second.Should().BeEquivalentTo(first, options => options.WithStrictOrdering());
        first.Revision.Should().Be("fixture-mixed");
        first.TotalCount.Should().Be(rows.Length);
        first.ValidCount.Should().Be(5);
        first.RejectedCount.Should().Be(7);
        first.Rows.Select(row => row.RowNumber).Should().Equal(Enumerable.Range(1, rows.Length));
        first.Rows.Select(row => row.LegacyId).Should().Equal(rows.Select(row => row.LegacyId));
        first.Rows.Select(row => row.QuestionId).Should().Equal(rows.Select(row => row.Version?.QuestionId));
        first.Rows.Select(row => row.VersionId).Should().Equal(rows.Select(row => row.Version?.VersionId));
        first.Rows
            .Where(row => row.Disposition == SyntheticQuestionDisposition.Valid)
            .Select(row => row.RowNumber).Should().Equal(1, 2, 3, 4, 11);
        first.Rows.Where(row => row.Disposition == SyntheticQuestionDisposition.Valid)
            .Should().OnlyContain(row => row.Issues.Count == 0);
        first.Rows.Where(row => row.Disposition == SyntheticQuestionDisposition.Rejected)
            .Should().OnlyContain(row => row.Issues.Count > 0);

        first.Rows[4].Issues.Should().BeEquivalentTo(new QuestionIssue[]
        {
            new("LegacyId", "duplicate"),
            new("QuestionId", "duplicate"),
            new("VersionId", "duplicate"),
            new("CorrectOptionId", "unknown_option"),
        });
        first.Rows[5].Issues.Should().BeEquivalentTo(new QuestionIssue[]
        {
            new("LegacyId", "duplicate"),
            new("QuestionId", "duplicate"),
            new("RightsStatus", "required"),
        });
        first.Rows[6].Issues.Should().BeEquivalentTo(new QuestionIssue[]
        {
            new("VersionId", "duplicate"),
            new("MediaReference", "required"),
        });
        first.Rows[7].Issues.Should().BeEquivalentTo(new QuestionIssue[]
        {
            new("LegacyId", "required"),
            new("QuestionId", "required"),
            new("VersionId", "required"),
        });
        first.Rows[8].Grade.Should().BeNull();
        first.Rows[8].Kind.Should().Be(QuestionKind.Order);
        first.Rows[8].Issues.Should().Contain(new QuestionIssue("Grade", "invalid"));
        first.Rows[9].Grade.Should().Be(4);
        first.Rows[9].Kind.Should().BeNull();
        first.Rows[9].Issues.Should().Contain(new QuestionIssue("Kind", "invalid"));
        first.Rows[11].Issues.Should().Contain(new QuestionIssue("ExplanationVi", "required"));
        first.Rows[11].Issues.Should().Contain(new QuestionIssue("Options[1].Label", "duplicate"));

        first.GradeTypeTallies
            .Select(tally => (tally.Grade, tally.Kind, tally.TotalCount, tally.ValidCount, tally.RejectedCount))
            .Should().Equal(
                (3, QuestionKind.Choice, 5, 2, 3),
                (3, QuestionKind.Listen, 2, 1, 1),
                (4, QuestionKind.Fill, 2, 1, 1),
                (5, QuestionKind.Order, 1, 1, 0));
    }

    [Fact]
    public void Reconcile_WhenReportingRejectedRows_OmitsPrivateContent()
    {
        const int rejectedKey = 76481299;
        const string transcriptMarker = "FIXTURE_TRANSCRIPT_CANARY";
        const string explanationMarker = "FIXTURE_EXPLANATION_CANARY";
        const string fillMarker = "FIXTURE_FILL_ANSWER_CANARY";
        const string aliasMarker = "FIXTURE_ALIAS_CANARY";
        SyntheticQuestionRow[] rows =
        [
            new("bad-audio", QuestionFixtures.Listen() with
            {
                CorrectOptionId = rejectedKey,
                Transcript = transcriptMarker,
                ExplanationVi = explanationMarker,
                MediaReference = null,
            }),
            new("bad-fill", QuestionFixtures.Fill() with
            {
                CanonicalAnswer = fillMarker,
                Aliases = ["", aliasMarker],
            }),
        ];

        var report = SyntheticQuestionDryRun.Reconcile("fixture-redaction", rows);

        report.RejectedCount.Should().Be(2);
        report.Rows[0].Issues.Should().Contain(new QuestionIssue("CorrectOptionId", "unknown_option"));
        report.Rows[1].Issues.Should().Contain(new QuestionIssue("Aliases[0]", "required"));
        var payload = JsonSerializer.Serialize(report);
        payload.Should().NotContain("76481299").And.NotContain(transcriptMarker)
            .And.NotContain(explanationMarker).And.NotContain(fillMarker).And.NotContain(aliasMarker);
    }
}
