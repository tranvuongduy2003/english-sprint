namespace EnglishSprint.Domain.Questions;

public sealed record QuestionIssue(string Field, string Code);

public sealed record QuestionVersionValidation(QuestionVersion? Version, IReadOnlyList<QuestionIssue> Issues)
{
    internal static bool IsSupportedGrade(int? grade) => grade is >= 3 and <= 5;

    internal static bool IsSupportedKind(QuestionKind kind) =>
        kind is QuestionKind.Choice or QuestionKind.Fill or QuestionKind.Order or QuestionKind.Listen;

    internal static List<QuestionIssue> FindIssues(QuestionVersionInput input)
    {
        var issues = new List<QuestionIssue>();

        RequirePositive(input.QuestionId, nameof(input.QuestionId), issues);
        RequirePositive(input.VersionId, nameof(input.VersionId), issues);
        RequirePositive(input.VersionNumber, nameof(input.VersionNumber), issues);
        if (!IsSupportedGrade(input.Grade))
        {
            issues.Add(new(nameof(input.Grade), input.Grade is null ? "required" : "invalid"));
        }

        RequireText(input.Prompt, nameof(input.Prompt), issues);
        RequireText(input.ExplanationVi, nameof(input.ExplanationVi), issues);
        RequireText(input.SourceKind, nameof(input.SourceKind), issues);
        RequireText(input.RightsStatus, nameof(input.RightsStatus), issues);

        switch (input.Kind)
        {
            case QuestionKind.Choice:
                CheckOptions(input, issues);
                break;
            case QuestionKind.Fill:
                CheckFill(input, issues);
                break;
            case QuestionKind.Order:
                CheckOrder(input, issues);
                break;
            case QuestionKind.Listen:
                CheckOptions(input, issues);
                RequirePositive(input.MediaReference, nameof(input.MediaReference), issues);
                break;
            default:
                issues.Add(new(nameof(input.Kind), "invalid"));
                break;
        }

        return issues;
    }

    private static void CheckOptions(QuestionVersionInput input, List<QuestionIssue> issues)
    {
        var optionIds = new HashSet<int>();
        var labels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (input.Options is null)
        {
            issues.Add(new(nameof(input.Options), "required"));
        }
        else
        {
            if (input.Options.Count != 4)
            {
                issues.Add(new(nameof(input.Options), "invalid_count"));
            }

            for (var index = 0; index < input.Options.Count; index++)
            {
                var option = input.Options[index];
                CheckElementId(option.Id, $"Options[{index}].Id", optionIds, issues);

                var field = $"Options[{index}].Label";
                if (string.IsNullOrWhiteSpace(option.Label))
                {
                    issues.Add(new(field, "required"));
                    continue;
                }

                try
                {
                    if (!labels.Add(option.Label.Trim().Normalize()))
                    {
                        issues.Add(new(field, "duplicate"));
                    }
                }
                catch (ArgumentException)
                {
                    issues.Add(new(field, "invalid"));
                }
            }
        }

        RequirePositive(input.CorrectOptionId, nameof(input.CorrectOptionId), issues);
        if (input.Options is not null && input.CorrectOptionId is int correctId && correctId > 0 && !optionIds.Contains(correctId))
        {
            issues.Add(new(nameof(input.CorrectOptionId), "unknown_option"));
        }
    }

    private static void CheckFill(QuestionVersionInput input, List<QuestionIssue> issues)
    {
        RequireText(input.CanonicalAnswer, nameof(input.CanonicalAnswer), issues);
        if (input.FillComparison != FillComparison.Ordinal)
        {
            issues.Add(new(nameof(input.FillComparison), input.FillComparison is null ? "required" : "invalid"));
        }

        if (input.Aliases is not null)
        {
            for (var index = 0; index < input.Aliases.Count; index++)
            {
                RequireText(input.Aliases[index], $"Aliases[{index}]", issues);
            }
        }
    }

    private static void CheckOrder(QuestionVersionInput input, List<QuestionIssue> issues)
    {
        var tokenIds = new HashSet<int>();
        if (input.Tokens is null)
        {
            issues.Add(new(nameof(input.Tokens), "required"));
        }
        else
        {
            if (input.Tokens.Count == 0)
            {
                issues.Add(new(nameof(input.Tokens), "invalid_count"));
            }

            for (var index = 0; index < input.Tokens.Count; index++)
            {
                var token = input.Tokens[index];
                CheckElementId(token.Id, $"Tokens[{index}].Id", tokenIds, issues);
                RequireText(token.Value, $"Tokens[{index}].Value", issues);
            }
        }

        if (input.Joiner is not (OrderJoiner.Space or OrderJoiner.Empty))
        {
            issues.Add(new(nameof(input.Joiner), input.Joiner is null ? "required" : "invalid"));
        }

        if (input.CanonicalTokenIds is null)
        {
            issues.Add(new(nameof(input.CanonicalTokenIds), "required"));
        }
        else if (input.CanonicalTokenIds.Count == 0 ||
                 input.CanonicalTokenIds.Count != tokenIds.Count ||
                 !tokenIds.SetEquals(input.CanonicalTokenIds))
        {
            issues.Add(new(nameof(input.CanonicalTokenIds), "invalid_permutation"));
        }
    }

    private static void CheckElementId(int id, string field, HashSet<int> elementIds, List<QuestionIssue> issues)
    {
        if (id <= 0)
        {
            issues.Add(new(field, "invalid"));
        }
        else if (!elementIds.Add(id))
        {
            issues.Add(new(field, "duplicate"));
        }
    }

    private static void RequirePositive(long? value, string field, List<QuestionIssue> issues)
    {
        if (value is null)
        {
            issues.Add(new(field, "required"));
        }
        else if (value <= 0)
        {
            issues.Add(new(field, "invalid"));
        }
    }

    private static void RequireText(string? value, string field, List<QuestionIssue> issues)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            issues.Add(new(field, "required"));
        }
    }
}
