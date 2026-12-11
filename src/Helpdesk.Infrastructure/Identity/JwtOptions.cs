using System.ComponentModel.DataAnnotations;

namespace Helpdesk.Infrastructure.Identity;

public sealed class JwtOptions
{
    public const string Section = "Jwt";

    [Required]
    public string Issuer { get; init; } = "helpdesk";

    [Required]
    public string Audience { get; init; } = "helpdesk";

    /// <summary>HMAC key, at least 32 bytes. Comes from configuration or secrets, never from source control in production.</summary>
    [Required, MinLength(32)]
    public string SigningKey { get; init; } = string.Empty;

    [Range(1, 120)]
    public int AccessTokenMinutes { get; init; } = 15;

    [Range(1, 90)]
    public int RefreshTokenDays { get; init; } = 7;
}
