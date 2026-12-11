using Helpdesk.Application.Abstractions.Auth;
using Microsoft.AspNetCore.Authorization;

namespace Helpdesk.Api.Infrastructure;

public static class Policies
{
    public const string Staff = nameof(Staff);
    public const string Admin = nameof(Admin);
    public const string Customer = nameof(Customer);

    public static AuthorizationBuilder AddHelpdeskPolicies(this AuthorizationBuilder builder) => builder
        .AddPolicy(Staff, p => p.RequireRole(Roles.Admin, Roles.Agent))
        .AddPolicy(Admin, p => p.RequireRole(Roles.Admin))
        .AddPolicy(Customer, p => p.RequireRole(Roles.Customer));
}
