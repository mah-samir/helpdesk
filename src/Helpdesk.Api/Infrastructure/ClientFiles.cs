using Microsoft.Net.Http.Headers;

namespace Helpdesk.Api.Infrastructure;

/// <summary>
/// Caching for the Angular files when the API serves them (the live demo image). The same rules as
/// client/nginx.conf: hashed bundles are cached for a year, index.html and translations never.
/// </summary>
internal static class ClientFiles
{
    private static readonly string[] LongLived = [".js", ".css", ".woff", ".woff2", ".svg", ".png", ".ico"];

    public static StaticFileOptions Options { get; } = new()
    {
        OnPrepareResponse = context =>
        {
            var path = context.Context.Request.Path.Value ?? string.Empty;
            var cacheForever = !path.StartsWith("/i18n/", StringComparison.OrdinalIgnoreCase)
                && LongLived.Contains(Path.GetExtension(context.File.Name), StringComparer.OrdinalIgnoreCase);

            context.Context.Response.Headers[HeaderNames.CacheControl] = cacheForever
                ? "public, max-age=31536000, immutable"
                : "no-cache";
        },
    };
}
