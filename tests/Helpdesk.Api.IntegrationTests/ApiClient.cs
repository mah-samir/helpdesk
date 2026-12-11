using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Helpdesk.Api.Controllers;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Helpdesk.Api.IntegrationTests;

/// <summary>A signed-in browser: keeps the refresh cookie and sends the access token on every call.</summary>
public sealed class ApiClient
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private ApiClient(HttpClient http) => Http = http;

    public HttpClient Http { get; }

    public SessionResponse? Session { get; private set; }

    public static ApiClient Anonymous(HelpdeskApiFactory factory) =>
        new(factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true }));

    public static async Task<ApiClient> RegisterCompanyAsync(HelpdeskApiFactory factory, string? slug = null)
    {
        slug ??= $"co-{Guid.NewGuid():N}"[..12];
        var client = Anonymous(factory);
        await client.SignInAsync("/api/auth/register-company", new
        {
            companyName = $"Company {slug}",
            slug,
            fullName = "Admin User",
            email = $"admin@{slug}.test",
            password = "Passw0rd!",
        });
        return client;
    }

    public static async Task<ApiClient> RegisterCustomerAsync(HelpdeskApiFactory factory, string tenantSlug)
    {
        var client = Anonymous(factory);
        await client.SignInAsync("/api/auth/register-customer", new
        {
            tenantSlug,
            fullName = "Customer User",
            email = $"customer-{Guid.NewGuid():N}@example.test",
            password = "Passw0rd!",
        });
        return client;
    }

    public async Task SignInAsync(string url, object body)
    {
        var response = await Http.PostAsJsonAsync(url, body, Json);
        await response.EnsureSuccessAsync();
        UseSession((await response.Content.ReadFromJsonAsync<SessionResponse>(Json))!);
    }

    public void UseSession(SessionResponse session)
    {
        Session = session;
        Http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
    }

    public async Task<T> GetAsync<T>(string url)
    {
        var response = await Http.GetAsync(url);
        await response.EnsureSuccessAsync();
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    public async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await Http.PostAsJsonAsync(url, body, Json);
        await response.EnsureSuccessAsync();
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    public async Task<T> PutAsync<T>(string url, object body)
    {
        var response = await Http.PutAsJsonAsync(url, body, Json);
        await response.EnsureSuccessAsync();
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    public Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body = null) =>
        Http.SendAsync(new HttpRequestMessage(method, url)
        {
            Content = body is null ? null : JsonContent.Create(body, options: Json),
        });
}

public sealed record Problem(int Status, string Title, string? Code, Dictionary<string, string[]>? Errors);

internal static class HttpResponseExtensions
{
    public static async Task EnsureSuccessAsync(this HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"{(int)response.StatusCode} {response.RequestMessage?.RequestUri}: {body}");
        }
    }

    public static async Task<Problem> ShouldFailWithAsync(this HttpResponseMessage response, HttpStatusCode status)
    {
        response.StatusCode.ShouldBe(status, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<Problem>(ApiClient.Json))!;
    }
}
