using Helpdesk.Application.Abstractions.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Helpdesk.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>Applies migrations and makes sure the three roles exist. Safe to run on every start.</summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));

        if (db.Database.IsRelational())
        {
            await MigrateWithRetryAsync(db, logger, cancellationToken);
        }

        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in Roles.All)
        {
            if (!await roles.RoleExistsAsync(role))
            {
                await roles.CreateAsync(new IdentityRole<Guid>(role) { Id = Guid.CreateVersion7() });
            }
        }
    }

    // Azure SQL errors that mean "not available yet, try again": a serverless database that paused
    // while idle answers 40613 until it has resumed, which can take a minute.
    private static readonly HashSet<int> TransientErrors = [-2, 233, 4060, 10928, 10929, 40197, 40501, 40613, 49918, 49919, 49920];

    private static async Task MigrateWithRetryAsync(AppDbContext db, ILogger logger, CancellationToken cancellationToken)
    {
        const int maxAttempts = 12;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                logger.LogInformation("Applying database migrations");
                await db.Database.MigrateAsync(cancellationToken);
                return;
            }
            catch (SqlException ex) when (attempt < maxAttempts && TransientErrors.Contains(ex.Number))
            {
                logger.LogWarning("Database not available yet (error {Number}); retrying in 10 seconds ({Attempt}/{Max})", ex.Number, attempt, maxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
            }
        }
    }
}
