namespace Helpdesk.Api.Infrastructure;

/// <summary>
/// The refresh token lives in an HttpOnly cookie scoped to /api/auth: scripts can't read it
/// (so an XSS bug can't steal it) and the browser only sends it to the auth endpoints.
/// </summary>
internal static class RefreshTokenCookie
{
    public const string Name = "hd_refresh";
    private const string Path = "/api/auth";

    public static void Write(HttpResponse response, string token, DateTimeOffset expires, bool secure) =>
        response.Cookies.Append(Name, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Strict,
            Path = Path,
            Expires = expires,
        });

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public static void Clear(HttpResponse response, bool secure) =>
        response.Cookies.Delete(Name, new CookieOptions { Path = Path, Secure = secure, HttpOnly = true, SameSite = SameSiteMode.Strict });
}
