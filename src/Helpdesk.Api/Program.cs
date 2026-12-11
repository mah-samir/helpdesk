using System.Globalization;
using System.Text.Json.Serialization;
using Helpdesk.Api.Infrastructure;
using Helpdesk.Api.Realtime;
using Helpdesk.Api.Services;
using Helpdesk.Application;
using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Services;
using Helpdesk.Infrastructure;
using Helpdesk.Infrastructure.Identity;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Localization;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// On Render the public address is known only once the service exists, and Render passes it in
// RENDER_EXTERNAL_URL. Use it for links in emails unless App__ClientUrl was set on purpose.
if (Environment.GetEnvironmentVariable("RENDER_EXTERNAL_URL") is { Length: > 0 } renderUrl
    && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("App__ClientUrl")))
{
    builder.Configuration["App:ClientUrl"] = renderUrl;
}

builder.Host.UseSerilog((context, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddSingleton<IRealtimeNotifier, SignalRNotifier>();

// Authentication: short-lived JWT access tokens. SignalR can't send headers on WebSockets,
// so for the hub the token comes in the query string instead.
var jwt = builder.Configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(jwt.SigningKey)),
            NameClaimType = "name",
            RoleClaimType = HelpdeskClaims.Role,
            ClockSkew = TimeSpan.FromSeconds(30),
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                {
                    context.Token = token;
                }

                return Task.CompletedTask;
            },
        };
    });
builder.Services.AddAuthorizationBuilder().AddHelpdeskPolicies();

builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services
    .AddSignalR()
    .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddHelpdeskRateLimiting(builder.Configuration);
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database", tags: ["ready"]);

builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

// English and Arabic. The Angular app sends Accept-Language with the user's chosen language.
string[] cultures = ["en", "ar"];
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.SetDefaultCulture("en").AddSupportedCultures(cultures).AddSupportedUICultures(cultures);
    options.RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()];
});

var app = builder.Build();

if (app.Configuration.GetValue("Database:MigrateOnStartup", defaultValue: true))
{
    await app.Services.InitializeDatabaseAsync();

    if (app.Configuration.GetValue<bool>("Database:SeedDemoData"))
    {
        await app.Services.SeedDemoDataAsync();
    }
}

// Request logging goes first so it records the status code the exception handler chose.
// Localization comes before the exception handler: a culture set further in doesn't flow back out,
// so error messages would otherwise always be in English.
app.UseSerilogRequestLogging();
app.UseRequestLocalization();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("Helpdesk API"));
}

// The single-container image (root Dockerfile, used for the live demo) puts the built Angular app in
// wwwroot, and the API serves it, so the browser sees one origin as it does behind nginx locally.
var serveClient = app.Environment.WebRootFileProvider.GetFileInfo("index.html").Exists;
if (serveClient)
{
    app.UseStaticFiles(ClientFiles.Options);
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapHub<HelpdeskHub>("/hubs/helpdesk");
app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new() { Predicate = check => check.Tags.Contains("ready") });

if (serveClient)
{
    // Unknown API paths stay 404s; every other path that isn't a file is an Angular route.
    app.MapFallback("/api/{**path}", () => Results.NotFound());
    app.MapFallbackToFile("{*path:nonfile}", "index.html", ClientFiles.Options);
}

app.Run();

/// <summary>Exposed so integration tests can start the app with WebApplicationFactory.</summary>
public partial class Program;
