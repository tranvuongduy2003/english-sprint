using System.Text.Json;
using EnglishSprint.Api.Common;
using EnglishSprint.Api.Middleware;
using EnglishSprint.Application.Exceptions;
using EnglishSprint.Domain.Exceptions;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging.Abstractions;
using ApplicationException = EnglishSprint.Application.Exceptions.ApplicationException;

namespace EnglishSprint.Api.IntegrationTests.Infrastructure;

public sealed class ExceptionHandlingMiddlewareTests
{
    [Theory]
    [InlineData("not-found", StatusCodes.Status404NotFound, "PROFILE_NOT_FOUND")]
    [InlineData("unauthorized", StatusCodes.Status401Unauthorized, "SESSION_REQUIRED")]
    [InlineData("conflict", StatusCodes.Status409Conflict, "CONCURRENCY_CONFLICT")]
    [InlineData("business-rule", StatusCodes.Status422UnprocessableEntity, "DISPLAY_NAME_INVALID")]
    [InlineData("domain", StatusCodes.Status422UnprocessableEntity, "DOMAIN_ERROR")]
    [InlineData("application", StatusCodes.Status422UnprocessableEntity, "APPLICATION_ERROR")]
    [InlineData("unexpected", StatusCodes.Status500InternalServerError, "INTERNAL_ERROR")]
    public async Task RequestFailure_ReturnsProblemDetails(string failure, int status, string code)
    {
        const string failureMessage = "Synthetic request failed.";
        Exception exception = failure switch
        {
            "not-found" => new NotFoundException("PROFILE_NOT_FOUND", failureMessage),
            "unauthorized" => new UnauthorizedApplicationException("SESSION_REQUIRED", failureMessage),
            "conflict" => new ConcurrencyConflictException(failureMessage),
            "business-rule" => new BusinessRuleValidationException("DISPLAY_NAME_INVALID", failureMessage),
            "domain" => new DomainException(failureMessage),
            "application" => new ApplicationException(failureMessage),
            _ => new InvalidOperationException(failureMessage),
        };
        var middleware = new ExceptionHandlingMiddleware(
            _ => Task.FromException(exception), NullLogger<ExceptionHandlingMiddleware>.Instance);
        var context = new DefaultHttpContext();
        using var body = new MemoryStream();
        context.Response.Body = body;

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(status);
        context.Response.ContentType.Should().Be("application/problem+json");
        body.Position = 0;
        var problem = await JsonSerializer.DeserializeAsync<ApiProblemDetails>(body, JsonSerializerOptions.Web);
        problem.Should().NotBeNull();
        problem!.Status.Should().Be(status);
        problem.Code.Should().Be(code);
        problem.Type.Should().Be($"/errors/{code.ToLowerInvariant()}");
        var expectedMessage = failure == "unexpected" ? "An unexpected error occurred." : failureMessage;
        problem.Title.Should().Be(expectedMessage);
        problem.Detail.Should().Be(expectedMessage);
    }

    [Fact]
    public async Task InvalidBodyAfterResponseStarts_DoesNotOverwriteResponse()
    {
        var features = new FeatureCollection();
        var response = new StartedResponseFeature { StatusCode = StatusCodes.Status202Accepted };
        features.Set<IHttpResponseFeature>(response);
        var context = new DefaultHttpContext(features);
        var middleware = new InvalidRequestMiddleware(_ => Task.FromException(new JsonException()));

        await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.InvokeAsync(context));

        response.StatusCode.Should().Be(StatusCodes.Status202Accepted);
    }

    private sealed class StartedResponseFeature : HttpResponseFeature
    {
        public override bool HasStarted => true;
    }
}
