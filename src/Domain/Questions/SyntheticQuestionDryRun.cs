using EnglishSprint.Domain.Exceptions;

namespace EnglishSprint.Domain.Questions;

public static class SyntheticQuestionDryRun
{
    public static SyntheticQuestionReport Reconcile(string revision, IReadOnlyList<SyntheticQuestionRow> rows)
    {
        if (string.IsNullOrWhiteSpace(revision))
        {
            throw new BusinessRuleValidationException("QUESTION_REVISION_REQUIRED", "A fixture revision is required.");
        }

        ArgumentNullException.ThrowIfNull(rows);
        var batch = rows.ToArray();
        var legacyKeys = batch.Select(row => LegacyKey(row?.LegacyId)).ToArray();
        var duplicateLegacyIds = Duplicates(legacyKeys.OfType<string>(), StringComparer.Ordinal);
        var duplicateQuestionIds = Duplicates(batch.Select(row => row?.Version?.QuestionId).OfType<long>());
        var duplicateVersionIds = Duplicates(batch.Select(row => row?.Version?.VersionId).OfType<long>());
        var outcomes = new SyntheticQuestionRowOutcome[batch.Length];

        for (var index = 0; index < batch.Length; index++)
        {
            var row = batch[index];
            var input = row?.Version;
            var issues = input is null
                ? new List<QuestionIssue> { new(nameof(SyntheticQuestionRow.Version), "required") }
                : QuestionVersionValidation.FindIssues(input);

            var legacyKey = legacyKeys[index];
            if (legacyKey is null)
            {
                issues.Add(new(nameof(SyntheticQuestionRow.LegacyId), "required"));
            }
            else if (duplicateLegacyIds.Contains(legacyKey))
            {
                issues.Add(new(nameof(SyntheticQuestionRow.LegacyId), "duplicate"));
            }

            if (input?.QuestionId is long questionId && duplicateQuestionIds.Contains(questionId))
            {
                issues.Add(new(nameof(input.QuestionId), "duplicate"));
            }

            if (input?.VersionId is long versionId && duplicateVersionIds.Contains(versionId))
            {
                issues.Add(new(nameof(input.VersionId), "duplicate"));
            }

            outcomes[index] = new SyntheticQuestionRowOutcome(
                index + 1,
                row?.LegacyId,
                input?.QuestionId,
                input?.VersionId,
                QuestionVersionValidation.IsSupportedGrade(input?.Grade) ? input!.Grade : null,
                input is not null && QuestionVersionValidation.IsSupportedKind(input.Kind) ? input.Kind : null,
                issues.Count == 0 ? SyntheticQuestionDisposition.Valid : SyntheticQuestionDisposition.Rejected,
                issues.AsReadOnly());
        }

        var validCount = outcomes.Count(row => row.Disposition == SyntheticQuestionDisposition.Valid);
        var tallies = outcomes
            .Where(row => row.Grade.HasValue && row.Kind.HasValue)
            .GroupBy(row => (Grade: row.Grade!.Value, Kind: row.Kind!.Value))
            .OrderBy(group => group.Key.Grade)
            .ThenBy(group => group.Key.Kind)
            .Select(group =>
            {
                var total = group.Count();
                var valid = group.Count(row => row.Disposition == SyntheticQuestionDisposition.Valid);
                return new GradeTypeTally(group.Key.Grade, group.Key.Kind, total, valid, total - valid);
            })
            .ToArray();

        return new SyntheticQuestionReport(
            revision,
            batch.Length,
            validCount,
            batch.Length - validCount,
            Array.AsReadOnly(outcomes),
            Array.AsReadOnly(tallies));
    }

    private static string? LegacyKey(string? legacyId) =>
        string.IsNullOrWhiteSpace(legacyId) ? null : legacyId.Trim();

    private static HashSet<T> Duplicates<T>(IEnumerable<T> values, IEqualityComparer<T>? comparer = null)
    {
        var seen = new HashSet<T>(comparer);
        var duplicates = new HashSet<T>(comparer);
        foreach (var value in values)
        {
            if (!seen.Add(value))
            {
                duplicates.Add(value);
            }
        }

        return duplicates;
    }
}

public sealed record SyntheticQuestionRow(string? LegacyId, QuestionVersionInput? Version);

public enum SyntheticQuestionDisposition
{
    Valid,
    Rejected
}

public sealed record SyntheticQuestionRowOutcome(
    int RowNumber,
    string? LegacyId,
    long? QuestionId,
    long? VersionId,
    int? Grade,
    QuestionKind? Kind,
    SyntheticQuestionDisposition Disposition,
    IReadOnlyList<QuestionIssue> Issues);

public sealed record GradeTypeTally(int Grade, QuestionKind Kind, int TotalCount, int ValidCount, int RejectedCount);

public sealed record SyntheticQuestionReport(
    string Revision,
    int TotalCount,
    int ValidCount,
    int RejectedCount,
    IReadOnlyList<SyntheticQuestionRowOutcome> Rows,
    IReadOnlyList<GradeTypeTally> GradeTypeTallies);
