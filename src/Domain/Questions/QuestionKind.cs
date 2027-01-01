namespace EnglishSprint.Domain.Questions;

public enum QuestionKind
{
    Unspecified,
    Choice,
    Fill,
    Order,
    Listen
}

public enum OrderJoiner
{
    Unspecified,
    Space,
    Empty
}

public enum FillComparison
{
    Unspecified,
    Ordinal
}
