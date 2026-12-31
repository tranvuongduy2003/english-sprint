using EnglishSprint.Domain.Questions;

namespace EnglishSprint.Domain.UnitTests.Questions;

internal static class QuestionFixtures
{
    internal static QuestionVersion Validate(QuestionVersionInput input) =>
        Assert.IsType<QuestionVersion>(QuestionVersion.Validate(input).Version);

    internal static QuestionVersionInput Choice(long questionId = 101, long versionId = 201, int grade = 3) =>
        Common(questionId, versionId, grade, QuestionKind.Choice, "Which word names a fruit?") with
        {
            Options =
            [
                new(42, "Bridge"),
                new(17, "Apple"),
                new(38, "Book"),
                new(23, "Window"),
            ],
            CorrectOptionId = 17,
        };

    internal static QuestionVersionInput Fill(long questionId = 102, long versionId = 202, int grade = 4) =>
        Common(questionId, versionId, grade, QuestionKind.Fill, "Complete the sentence: Red is a ___.") with
        {
            CanonicalAnswer = "color",
            Aliases = ["colour"],
            FillComparison = FillComparison.Ordinal,
        };

    internal static QuestionVersionInput Order(long questionId = 103, long versionId = 203, int grade = 5) =>
        Common(questionId, versionId, grade, QuestionKind.Order, "Arrange the letters to make a word meaning 'notices'.") with
        {
            Tokens = [new(47, "E"), new(18, "S"), new(92, "E"), new(31, "S")],
            CanonicalTokenIds = [18, 47, 92, 31],
            Joiner = OrderJoiner.Empty,
        };

    internal static QuestionVersionInput Listen(long questionId = 104, long versionId = 204, int grade = 3) =>
        Choice(questionId, versionId, grade) with
        {
            Kind = QuestionKind.Listen,
            Prompt = "Which animal is named in the clip?",
            Options =
            [
                new(63, "Rabbit"),
                new(21, "Cat"),
                new(19, "Dog"),
                new(52, "Frog"),
            ],
            CorrectOptionId = 19,
            MediaReference = 301,
            Transcript = "A dog is waiting by the door.",
        };

    private static QuestionVersionInput Common(
        long questionId, long versionId, int grade, QuestionKind kind, string prompt) =>
        new()
        {
            QuestionId = questionId,
            VersionId = versionId,
            VersionNumber = 1,
            Grade = grade,
            Kind = kind,
            Prompt = prompt,
            ExplanationVi = "Giải thích cho câu hỏi mẫu.",
            SourceKind = "ORIGINAL",
            RightsStatus = "FIXTURE",
        };
}
