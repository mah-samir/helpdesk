using System.Net;
using System.Net.Http.Json;
using Helpdesk.Api.Controllers;
using Helpdesk.Application.Features.Auth;

namespace Helpdesk.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class AuthTests(HelpdeskApiFactory factory)
{
    [Fact]
    public async Task Registering_a_company_signs_in_its_admin()
    {
        var admin = await ApiClient.RegisterCompanyAsync(factory);

        var me = await admin.GetAsync<CurrentUserDto>("/api/auth/me");

        me.Role.ShouldBe("Admin");
        me.TenantSlug.ShouldStartWith("co-");
    }

    [Fact]
    public async Task Login_gives_the_same_error_for_an_unknown_email_and_a_wrong_password()
    {
        var admin = await ApiClient.RegisterCompanyAsync(factory);
        var anonymous = ApiClient.Anonymous(factory);

        var wrongPassword = await anonymous.Http.PostAsJsonAsync("/api/auth/login", new { email = admin.Session!.User.Email, password = "Wrong1234" });
        var unknownEmail = await anonymous.Http.PostAsJsonAsync("/api/auth/login", new { email = "nobody@example.test", password = "Wrong1234" });

        var first = await wrongPassword.ShouldFailWithAsync(HttpStatusCode.Unauthorized);
        var second = await unknownEmail.ShouldFailWithAsync(HttpStatusCode.Unauthorized);
        first.Code.ShouldBe(second.Code);
    }

    [Fact]
    public async Task Refresh_rotates_the_token_and_reusing_an_old_one_signs_the_user_out_everywhere()
    {
        var admin = await ApiClient.RegisterCompanyAsync(factory);
        var oldCookie = await CurrentRefreshCookieAsync(admin);

        // A normal refresh: the browser gets a new access token and a new refresh cookie.
        var refreshed = await admin.PostAsync<SessionResponse>("/api/auth/refresh", new { });
        refreshed.AccessToken.ShouldNotBeNullOrEmpty();
        (await CurrentRefreshCookieAsync(admin)).ShouldNotBe(oldCookie);

        // Someone replays the old cookie (as if it was stolen): it's refused...
        var attacker = ApiClient.Anonymous(factory);
        var replay = await SendWithCookieAsync(attacker, oldCookie);
        replay.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // ...and the real user's newest token was revoked too, because the family was compromised.
        var afterReuse = await admin.Http.PostAsync("/api/auth/refresh", null);
        afterReuse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token()
    {
        var admin = await ApiClient.RegisterCompanyAsync(factory);
        var cookie = await CurrentRefreshCookieAsync(admin);

        (await admin.Http.PostAsync("/api/auth/logout", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await SendWithCookieAsync(ApiClient.Anonymous(factory), cookie)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Invited_agent_can_join_the_company_once()
    {
        var admin = await ApiClient.RegisterCompanyAsync(factory);
        var email = $"agent-{Guid.NewGuid():N}@example.test";

        await admin.PostAsync<object>("/api/team/invitations", new { email });
        var token = InvitationToken(email);

        var agent = ApiClient.Anonymous(factory);
        await agent.SignInAsync("/api/auth/accept-invitation", new { token, fullName = "Sara Agent", password = "Passw0rd!" });
        agent.Session!.User.Role.ShouldBe("Agent");
        agent.Session.User.TenantId.ShouldBe(admin.Session!.User.TenantId);

        var again = await ApiClient.Anonymous(factory).Http.PostAsJsonAsync("/api/auth/accept-invitation", new { token, fullName = "Someone", password = "Passw0rd!" });
        again.IsSuccessStatusCode.ShouldBeFalse();
    }

    [Fact]
    public async Task Customers_cannot_use_staff_endpoints()
    {
        var admin = await ApiClient.RegisterCompanyAsync(factory);
        var customer = await ApiClient.RegisterCustomerAsync(factory, admin.Session!.User.TenantSlug);

        (await customer.Http.GetAsync("/api/tickets")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await customer.Http.GetAsync("/api/dashboard")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await customer.Http.GetAsync("/api/team")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Validation_errors_are_translated_when_the_client_asks_for_arabic()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register-company")
        {
            Content = JsonContent.Create(new { companyName = "", slug = "Bad Slug", fullName = "", email = "nope", password = "short" }),
        };
        request.Headers.AcceptLanguage.ParseAdd("ar");

        var response = await ApiClient.Anonymous(factory).Http.SendAsync(request);

        var problem = await response.ShouldFailWithAsync(HttpStatusCode.BadRequest);
        problem.Errors.ShouldNotBeNull();
        problem.Errors.Keys.ShouldContain("email");
        problem.Errors["email"].ShouldAllBe(message => message.Any(c => c >= '؀' && c <= 'ۿ'));
    }

    [Fact]
    public async Task Errors_from_handlers_are_in_arabic_too()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { email = "nobody@example.test", password = "Wrong1234" }),
        };
        request.Headers.AcceptLanguage.ParseAdd("ar");

        var response = await ApiClient.Anonymous(factory).Http.SendAsync(request);

        var problem = await response.ShouldFailWithAsync(HttpStatusCode.Unauthorized);
        problem.Code.ShouldBe("auth.invalid_credentials");
        problem.Title.ShouldContain("كلمة المرور");
    }

    internal string InvitationToken(string email)
    {
        var mail = factory.Emails.Sent.Last(m => m.To == email);
        var start = mail.Body.IndexOf("token=", StringComparison.Ordinal) + "token=".Length;
        var end = mail.Body.IndexOfAny(['"', '&', '<', ' '], start);
        return Uri.UnescapeDataString(mail.Body[start..end]);
    }

    private static async Task<string> CurrentRefreshCookieAsync(ApiClient client)
    {
        // The test client keeps cookies in its handler; read the one the API set most recently.
        var response = await client.Http.PostAsync("/api/auth/refresh", null);
        await response.EnsureSuccessAsync();
        client.UseSession((await response.Content.ReadFromJsonAsync<SessionResponse>(ApiClient.Json))!);
        var header = response.Headers.GetValues("Set-Cookie").Single(h => h.StartsWith("hd_refresh=", StringComparison.Ordinal));
        return header["hd_refresh=".Length..header.IndexOf(';')];
    }

    private static Task<HttpResponseMessage> SendWithCookieAsync(ApiClient client, string cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        request.Headers.Add("Cookie", $"hd_refresh={cookie}");
        return client.Http.SendAsync(request);
    }
}
