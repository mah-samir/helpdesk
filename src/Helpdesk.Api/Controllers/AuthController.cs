using Helpdesk.Api.Infrastructure;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Features.Auth;
using Helpdesk.Application.Features.Team;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Helpdesk.Api.Controllers;

/// <summary>What the browser gets after signing in. The refresh token is in a cookie, not here.</summary>
public sealed record SessionResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAt, CurrentUserDto User);

[EnableRateLimiting(RateLimits.Auth)]
public sealed class AuthController(ISender sender, IConfiguration configuration) : ApiControllerBase(sender)
{
    private bool SecureCookies => configuration.GetValue("Auth:SecureCookies", defaultValue: true);

    /// <summary>Creates a company and its first admin, and signs the admin in.</summary>
    [HttpPost("register-company")]
    public async Task<ActionResult<SessionResponse>> RegisterCompany(RegisterCompanyCommand command, CancellationToken ct) =>
        StartSession(await Sender.Send(command, ct));

    /// <summary>Creates a customer account on a company's portal.</summary>
    [HttpPost("register-customer")]
    public async Task<ActionResult<SessionResponse>> RegisterCustomer(RegisterCustomerCommand command, CancellationToken ct) =>
        StartSession(await Sender.Send(command, ct));

    [HttpPost("accept-invitation")]
    public async Task<ActionResult<SessionResponse>> AcceptInvitation(AcceptInvitationCommand command, CancellationToken ct) =>
        StartSession(await Sender.Send(command, ct));

    [HttpPost("login")]
    public async Task<ActionResult<SessionResponse>> Login(LoginCommand command, CancellationToken ct) =>
        StartSession(await Sender.Send(command, ct));

    /// <summary>Swaps the refresh cookie for a new access token and a new refresh cookie.</summary>
    [HttpPost("refresh")]
    [EnableRateLimiting(RateLimits.Session)]
    public async Task<ActionResult<SessionResponse>> Refresh(CancellationToken ct)
    {
        var token = RefreshTokenCookie.Read(Request);
        if (string.IsNullOrEmpty(token))
        {
            return Unauthorized();
        }

        return StartSession(await Sender.Send(new RefreshSessionCommand(token), ct));
    }

    [HttpPost("logout")]
    [EnableRateLimiting(RateLimits.Session)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await Sender.Send(new LogoutCommand(RefreshTokenCookie.Read(Request)), ct);
        RefreshTokenCookie.Clear(Response, SecureCookies);
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    [DisableRateLimiting]
    public Task<CurrentUserDto> Me(CancellationToken ct) => Sender.Send(new GetCurrentUserQuery(), ct);

    private SessionResponse StartSession(AuthResult result)
    {
        RefreshTokenCookie.Write(Response, result.RefreshToken, result.RefreshTokenExpiresAt, SecureCookies);
        return new SessionResponse(result.AccessToken, result.AccessTokenExpiresAt, result.User);
    }
}
