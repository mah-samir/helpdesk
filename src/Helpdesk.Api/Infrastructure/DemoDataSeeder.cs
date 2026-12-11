using System.Security.Claims;
using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Features.Auth;
using Helpdesk.Application.Features.Tickets.Commands;
using Helpdesk.Domain.Tickets;
using Helpdesk.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Api.Infrastructure;

/// <summary>
/// Fills an empty database with a demo company so the app has something to show. It goes through
/// the same commands the API uses, acting as each demo user in turn, so every ticket gets real
/// history, SLA deadlines and notifications instead of hand-made rows.
/// </summary>
public static class DemoDataSeeder
{
    public const string Slug = "nile-coffee";
    public const string Password = "Demo1234";

    public static async Task SeedDemoDataAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<IApplicationDbContext>();

        if (await db.Tenants.IgnoreQueryFilters().AnyAsync(t => t.Slug == Slug, cancellationToken))
        {
            return;
        }

        var sender = provider.GetRequiredService<ISender>();
        var identity = provider.GetRequiredService<IIdentityService>();
        var http = provider.GetRequiredService<IHttpContextAccessor>();
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DemoDataSeeder));

        var signUp = await sender.Send(
            new RegisterCompanyCommand("Nile Coffee Roasters", Slug, "Mona Hassan", "admin@demo.test", Password),
            cancellationToken);
        var tenantId = signUp.User.TenantId;
        var admin = signUp.User.Id;

        var omar = await identity.CreateUserAsync(tenantId, "omar@demo.test", "Omar Khaled", Password, Roles.Agent, cancellationToken);
        var laila = await identity.CreateUserAsync(tenantId, "laila@demo.test", "Laila Mostafa", Password, Roles.Agent, cancellationToken);
        var youssef = await identity.CreateUserAsync(tenantId, "customer@demo.test", "Youssef Ali", Password, Roles.Customer, cancellationToken);
        var nour = await identity.CreateUserAsync(tenantId, "nour@demo.test", "Nour Ibrahim", Password, Roles.Customer, cancellationToken);

        var categories = await db.Categories.IgnoreQueryFilters()
            .Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Name, c => c.Id, cancellationToken);

        // Runs a command as one of the demo users by giving the request pipeline their claims.
        async Task<T> As<T>(UserAccount user, IRequest<T> command)
        {
            http.HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(HelpdeskClaims.UserId, user.Id.ToString()),
                    new Claim(HelpdeskClaims.TenantId, user.TenantId.ToString()),
                    new Claim(HelpdeskClaims.Role, user.Role),
                ], "demo")),
            };
            return await sender.Send(command, cancellationToken);
        }

        var adminUser = await identity.FindByIdAsync(admin, cancellationToken)
            ?? throw new InvalidOperationException("The demo admin was not created.");

        try
        {
            // 1. Fresh and unassigned, so the queue has something waiting.
            await As(youssef, new CreateTicketCommand(
                "Order #4821 arrived with a broken grinder",
                "The burr grinder in my order was cracked when I opened the box. Can you send a replacement?",
                TicketPriority.High, categories["General"], ["shipping", "damaged"]));

            // 2. Urgent, assigned and answered: waiting on the customer.
            var charged = await As(nour, new CreateTicketCommand(
                "I was charged twice for my subscription",
                "My card shows two payments of 450 EGP on the 3rd for the monthly beans subscription.",
                TicketPriority.Urgent, categories["Billing"], ["subscription"]));
            await As(adminUser, new AssignTicketCommand(charged.Id, laila.Id));
            await As(laila, new AddTicketMessageCommand(charged.Id,
                "Sorry about that, Nour. I can see the duplicate payment and I've started a refund. Could you confirm the last four digits of the card?",
                false));
            await As(laila, new AddTicketMessageCommand(charged.Id, "Refund requested from the payment provider.", true));
            await As(laila, new ChangeTicketStatusCommand(charged.Id, TicketStatus.Pending));

            // 3. Technical question in progress with Omar.
            var login = await As(youssef, new CreateTicketCommand(
                "Can't sign in to the mobile app",
                "The app says my password is wrong, but it works on the website.",
                TicketPriority.Normal, categories["Technical"], ["mobile", "login"]));
            await As(omar, new AssignTicketCommand(login.Id, omar.Id));
            await As(omar, new AddTicketMessageCommand(login.Id,
                "Thanks Youssef. Which version of the app do you have? You can find it under Settings, About.",
                false));
            await As(youssef, new AddTicketMessageCommand(login.Id, "It says 3.2.0.", false));

            // 4. Solved and closed, so the history shows the whole life of a ticket.
            var beans = await As(nour, new CreateTicketCommand(
                "Which beans are best for espresso?",
                "I just bought a home espresso machine. What would you recommend?",
                TicketPriority.Low, categories["General"], ["advice"]));
            await As(omar, new AssignTicketCommand(beans.Id, omar.Id));
            await As(omar, new AddTicketMessageCommand(beans.Id,
                "Our Sidamo dark roast is a good start: rich and low in acidity. Grind it fine and start with 18 grams.",
                false));
            await As(omar, new ChangeTicketStatusCommand(beans.Id, TicketStatus.Resolved));
            await As(omar, new ChangeTicketStatusCommand(beans.Id, TicketStatus.Closed));

            // 5. Priority raised by an agent, which recalculates the deadlines.
            var wholesale = await As(youssef, new CreateTicketCommand(
                "Wholesale prices for a cafe",
                "I'm opening a small cafe in Maadi and would like your wholesale price list.",
                TicketPriority.Low, categories["Billing"], ["wholesale"]));
            await As(laila, new ChangeTicketPriorityCommand(wholesale.Id, TicketPriority.High));
        }
        finally
        {
            http.HttpContext = null;
        }

        logger.LogInformation("Seeded the demo company {Slug}. Sign in as admin@demo.test with password {Password}", Slug, Password);
    }

}
