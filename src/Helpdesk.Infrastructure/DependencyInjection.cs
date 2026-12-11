using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Services;
using Helpdesk.Infrastructure.Authorization;
using Helpdesk.Infrastructure.Email;
using Helpdesk.Infrastructure.Identity;
using Helpdesk.Infrastructure.Jobs;
using Helpdesk.Infrastructure.Persistence;
using Helpdesk.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Quartz;

namespace Helpdesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddHttpContextAccessor();

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("Default")));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.Section).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<EmailOptions>().BindConfiguration(EmailOptions.Section);
        services.AddOptions<AppOptions>().BindConfiguration(AppOptions.Section);

        services.AddScoped<IIdentityService, IdentityService>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddScoped<ITicketAuthorizer, TicketAuthorizer>();
        services.AddSingleton<IAuthorizationHandler, TicketAuthorizationHandler>();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<IAppLinks, AppLinks>();

        if (configuration.GetValue("Sla:MonitorEnabled", defaultValue: true))
        {
            var interval = configuration.GetValue("Sla:CheckIntervalSeconds", defaultValue: 60);
            services.AddQuartz(q =>
            {
                q.AddJob<SlaMonitorJob>(job => job.WithIdentity(SlaMonitorJob.Key));
                q.AddTrigger(t => t
                    .ForJob(SlaMonitorJob.Key)
                    .WithIdentity("sla-monitor-trigger")
                    .StartNow()
                    .WithSimpleSchedule(s => s.WithIntervalInSeconds(interval).RepeatForever()));
            });
            services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);
        }

        return services;
    }
}
