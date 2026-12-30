using EnglishSprint.Api.Http;
using EnglishSprint.Api.Mapping;
using EnglishSprint.Application.Users.Commands;
using EnglishSprint.Contracts.Users;
using MediatR;

namespace EnglishSprint.Api.Endpoints;

internal sealed class ProfileEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPatch("/api/users/me", UpdateProfile)
            .WithName("UpdateProfile")
            .WithTags("Profile")
            .RequireAuthorization()
            .RequireCompleteJsonBody<UpdateProfileRequest>()
            .Accepts<UpdateProfileRequest>("application/json")
            .Produces<UpdateProfileResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static async Task<IResult> UpdateProfile(
        UpdateProfileRequest request,
        ISender sender)
    {
        var result = await sender.Send(
            new UpdateProfileCommand(request.DisplayName, request.Email));

        if (!result.IsSuccess)
        {
            return result.ToHttpResult();
        }

        var profile = result.Value!;
        return Results.Ok(
            new UpdateProfileResponse(
                profile.UserId,
                profile.DisplayName,
                profile.Email));
    }
}
