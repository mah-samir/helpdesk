using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Helpdesk.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class RateLimitTests(HelpdeskApiFactory factory)
{
    [Fact]
    public async Task Password_endpoints_are_limited_but_refreshing_a_session_is_not_counted_against_them()
    {
        // A host of its own with a tiny sign-in limit, so the counters start from zero.
        await using var limited = factory.WithWebHostBuilder(b => b.UseSetting("RateLimiting:AuthPermitsPerMinute", "2"));
        var http = limited.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        var slug = $"rl-{Guid.NewGuid():N}"[..12];
        var credentials = new { email = $"admin@{slug}.test", password = "Passw0rd!" };

        // 1 of 2: create the company, which signs the admin in.
        (await http.PostAsJsonAsync("/api/auth/register-company", new
        {
            companyName = "Rate limit test",
            slug,
            fullName = "Admin User",
            credentials.email,
            credentials.password,
        })).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Page loads refresh the session many times; none of that uses up the sign-in limit.
        for (var i = 0; i < 5; i++)
            (await http.PostAsync("/api/auth/refresh", null)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // 2 of 2 is allowed, the third password attempt in the minute is not.
        (await http.PostAsJsonAsync("/api/auth/login", credentials)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var third = await http.PostAsJsonAsync("/api/auth/login", credentials);

        var problem = await third.ShouldFailWithAsync(HttpStatusCode.TooManyRequests);
        problem.Code.ShouldBe("rate_limited");
    }
}
