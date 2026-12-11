using System.Collections.Concurrent;
using Helpdesk.Application.Abstractions.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Testcontainers.MsSql;

namespace Helpdesk.Api.IntegrationTests;

/// <summary>
/// Runs the real API in memory against a real SQL Server in Docker, so tests cover EF Core
/// mappings, migrations, query filters and the HTTP pipeline together. One database is shared
/// by all tests; each test creates its own companies, so tests don't depend on each other.
/// </summary>
public sealed class HelpdeskApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _sql = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public FakeEmailSender Emails { get; } = new();

    /// <summary>Starts at the real time so the access tokens the API issues are valid.</summary>
    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    public async Task InitializeAsync() => await _sql.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _sql.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _sql.GetConnectionString().Replace("Database=master", "Database=Helpdesk"));
        builder.UseSetting("Jwt:SigningKey", "integration-tests-signing-key-that-is-long-enough-123");
        builder.UseSetting("Auth:SecureCookies", "false");
        builder.UseSetting("Sla:MonitorEnabled", "false");
        builder.UseSetting("RateLimiting:AuthPermitsPerMinute", "10000");
        builder.UseSetting("Database:MigrateOnStartup", "true");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }
}

public sealed class FakeEmailSender : IEmailSender
{
    public ConcurrentBag<SentEmail> Sent { get; } = [];

    public Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken)
    {
        Sent.Add(new SentEmail(to, subject, htmlBody));
        return Task.CompletedTask;
    }
}

public sealed record SentEmail(string To, string Subject, string Body);

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<HelpdeskApiFactory>
{
    public const string Name = "api";
}
