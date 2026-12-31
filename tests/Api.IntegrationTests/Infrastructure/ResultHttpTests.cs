using EnglishSprint.Api.Common;
using EnglishSprint.Api.Mapping;
using EnglishSprint.Application.Common;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace EnglishSprint.Api.IntegrationTests.Infrastructure;

public sealed class ResultHttpTests
{
    [Theory]
    [InlineData("bad-request", StatusCodes.Status400BadRequest)]
    [InlineData("not-found", StatusCodes.Status404NotFound)]
    [InlineData("conflict", StatusCodes.Status409Conflict)]
    [InlineData("forbidden", StatusCodes.Status403Forbidden)]
    [InlineData("failure", StatusCodes.Status500InternalServerError)]
    public void FailureResult_ReturnsProblemDetailsWithMappedStatus(string errorType, int status)
    {
        const string code = "PROFILE_ACTION_FAILED";
        const string message = "The profile operation failed.";
        var error = errorType switch
        {
            "bad-request" => Error.BadRequest(code, message),
            "not-found" => Error.NotFound(code, message),
            "conflict" => Error.Conflict(code, message),
            "forbidden" => Error.Forbidden(code, message),
            _ => Error.Failure(code, message),
        };

        var result = Result.Failure(error).ToHttpResult();

        var problem = ReadProblem(result);
        problem.Status.Should().Be(status);
        problem.Code.Should().Be(code);
        problem.Title.Should().Be(message);
        problem.Detail.Should().Be(message);
        problem.Type.Should().Be("/errors/profile_action_failed");
    }

    [Fact]
    public void SuccessfulResultWithoutValue_ReturnsNoContent()
    {
        var result = Result.Success().ToHttpResult();

        result.Should().BeOfType<NoContent>();
    }

    [Fact]
    public void SuccessfulResultWithCustomResponse_ReturnsAcceptedValue()
    {
        const string value = "profile-change";

        var result = Result<string>.Success(value)
            .ToHttpResult(applicationValue => TypedResults.Accepted("/api/profile-changes", applicationValue));

        result.Should().BeOfType<Accepted<string>>().Which.Value.Should().Be(value);
    }

    [Fact]
    public void FailedValueResult_ReturnsProblemDetailsWithValidationExtensions()
    {
        var extensions = new Dictionary<string, object?> { ["field"] = "displayName" };
        var error = Error.Validation("DISPLAY_NAME_INVALID", "The display name is invalid.", extensions);

        var result = Result<string>.Failure(error).ToHttpResult();

        var problem = ReadProblem(result);
        problem.Status.Should().Be(StatusCodes.Status422UnprocessableEntity);
        problem.Code.Should().Be("DISPLAY_NAME_INVALID");
        problem.Extensions.Should().Contain("field", "displayName");
    }

    [Fact]
    public void SuccessfulCreation_ReturnsCreatedValueAndLocation()
    {
        const string value = "profile-change";
        const string location = "/api/profile-changes/profile-change";

        var result = Result<string>.Success(value)
            .ToCreatedHttpResult(applicationValue => $"/api/profile-changes/{applicationValue}");

        var created = result.Should().BeOfType<Created<string>>().Which;
        created.Location.Should().Be(location);
        created.Value.Should().Be(value);
    }

    [Fact]
    public void FailedCreation_ReturnsProblemDetails()
    {
        var error = Error.Conflict("PROFILE_CHANGED", "The profile changed before the request completed.");

        var result = Result<string>.Failure(error).ToCreatedHttpResult(_ => "/api/profile-changes");

        var problem = ReadProblem(result);
        problem.Status.Should().Be(StatusCodes.Status409Conflict);
        problem.Code.Should().Be("PROFILE_CHANGED");
    }

    private static ApiProblemDetails ReadProblem(Microsoft.AspNetCore.Http.IResult result) =>
        result.Should().BeOfType<ProblemHttpResult>().Which.ProblemDetails
            .Should().BeOfType<ApiProblemDetails>().Which;
}
