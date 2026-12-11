using System.Globalization;
using System.Resources;

namespace Helpdesk.Application.Common;

/// <summary>
/// Looks up user-facing text in Resources/Messages.resx (English) and Messages.ar.resx (Arabic),
/// using the culture the request asked for.
/// </summary>
public static class Text
{
    private static readonly ResourceManager Resources = new("Helpdesk.Application.Resources.Messages", typeof(Text).Assembly);

    public static string? Find(string key) => Resources.GetString(key, CultureInfo.CurrentUICulture);

    public static string Get(string key, string fallback) => Find(key) ?? fallback;
}
