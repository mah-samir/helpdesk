namespace Helpdesk.Application.Abstractions.Auth;

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);

public interface ITokenService
{
    TimeSpan RefreshTokenLifetime { get; }

    AccessToken CreateAccessToken(UserAccount user);

    /// <summary>A new random token to hand to the client. Only its hash is stored.</summary>
    string GenerateOpaqueToken();

    string Hash(string token);
}
