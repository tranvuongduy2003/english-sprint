using EnglishSprint.Domain.Exceptions;

namespace EnglishSprint.Domain.Questions;

public static class QuestionAvailability
{
    public static QuestionAvailabilityResult Check(
        int grade,
        int requiredTotal,
        IEnumerable<QuestionCandidate> candidates,
        IReadOnlyDictionary<QuestionKind, int>? quotas = null)
    {
        if (!QuestionVersionValidation.IsSupportedGrade(grade))
        {
            throw new BusinessRuleValidationException("QUESTION_AVAILABILITY_GRADE_INVALID", "The requested grade must be 3, 4, or 5.");
        }

        if (requiredTotal <= 0)
        {
            throw new BusinessRuleValidationException("QUESTION_AVAILABILITY_TOTAL_INVALID", "The requested question total must be positive.");
        }

        ArgumentNullException.ThrowIfNull(candidates);

        var requestedQuotas = quotas?.ToArray() ?? [];
        if (quotas is not null &&
            (requestedQuotas.Any(quota => !QuestionVersionValidation.IsSupportedKind(quota.Key) || quota.Value < 0)
                || requestedQuotas.Sum(quota => (long)quota.Value) != requiredTotal))
        {
            throw new BusinessRuleValidationException(
                "QUESTION_AVAILABILITY_QUOTAS_INVALID",
                "Quotas must use supported question kinds, be nonnegative, and add up to the requested total.");
        }

        var availableByKind = DistinctCandidates(candidates).Values
            .Where(candidate => candidate.Grade == grade)
            .GroupBy(candidate => candidate.Kind)
            .ToDictionary(group => group.Key, group => group.Count());

        var typeShortages = new List<QuestionTypeShortage>();
        foreach (var (kind, required) in requestedQuotas.OrderBy(quota => quota.Key))
        {
            var availableForType = availableByKind.GetValueOrDefault(kind);
            if (availableForType < required)
            {
                typeShortages.Add(new(kind, availableForType, required, required - availableForType));
            }
        }

        var availableTotal = availableByKind.Values.Sum();
        return new QuestionAvailabilityResult(
            grade, availableTotal, requiredTotal, Math.Max(0, requiredTotal - availableTotal), typeShortages.AsReadOnly());
    }

    private static Dictionary<long, QuestionCandidate> DistinctCandidates(IEnumerable<QuestionCandidate> candidates)
    {
        var distinct = new Dictionary<long, QuestionCandidate>();
        foreach (var candidate in candidates)
        {
            if (candidate.QuestionId <= 0 || !QuestionVersionValidation.IsSupportedGrade(candidate.Grade)
                || !QuestionVersionValidation.IsSupportedKind(candidate.Kind))
            {
                throw new BusinessRuleValidationException(
                    "QUESTION_AVAILABILITY_CANDIDATE_INVALID", "Each candidate needs a positive question ID, a supported grade, and a supported kind.");
            }

            if (!distinct.TryAdd(candidate.QuestionId, candidate) && distinct[candidate.QuestionId] != candidate)
            {
                throw new BusinessRuleValidationException(
                    "QUESTION_AVAILABILITY_CANDIDATE_CONFLICT", "A repeated question ID must have the same grade and kind.");
            }
        }

        return distinct;
    }
}

public readonly record struct QuestionCandidate(long QuestionId, int Grade, QuestionKind Kind);

public sealed record QuestionAvailabilityResult(
    int Grade, int Available, int Required, int Shortfall, IReadOnlyList<QuestionTypeShortage> TypeShortages);

public sealed record QuestionTypeShortage(QuestionKind Kind, int Available, int Required, int Shortfall);
