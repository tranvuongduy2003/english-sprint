using EnglishSprint.Application.Options;
using Microsoft.Extensions.Options;

namespace EnglishSprint.Api.Auth;

internal static class SessionCookieWriter
{
    public static void Append(
        HttpContext httpContext,
        Guid sessionId,
        DateTimeOffset expiresAt,
        AuthSessionOptions sessionOptions)
    {
        var maxAge = expiresAt - DateTimeOffset.UtcNow;
        if (maxAge <= TimeSpan.Zero)
        {
            maxAge = TimeSpan.FromHours(sessionOptions.ExpirationHours);
        }

        var cookieOptions = CreateOptions(httpContext);
        cookieOptions.MaxAge = maxAge;
        httpContext.Response.Cookies.Append(sessionOptions.CookieName, sessionId.ToString("D"), cookieOptions);
    }

    public static void Delete(HttpContext httpContext, AuthSessionOptions sessionOptions)
    {
        httpContext.Response.Cookies.Delete(sessionOptions.CookieName, CreateOptions(httpContext));
    }

    private static CookieOptions CreateOptions(HttpContext httpContext)
    {
        var isStaging = httpContext.RequestServices.GetRequiredService<IHostEnvironment>().IsStaging();
        var isHttps = httpContext.Request.IsHttps;

        return new CookieOptions
        {
            HttpOnly = true,
            Secure = isStaging || isHttps,
            SameSite = !isStaging && isHttps ? SameSiteMode.None : SameSiteMode.Lax,
            Path = "/",
        };
    }
}
