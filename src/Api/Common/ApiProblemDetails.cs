using Microsoft.AspNetCore.Mvc;

namespace EnglishSprint.Api.Common;

public sealed class ApiProblemDetails : ProblemDetails
{
    public string? Code { get; set; }
}
