namespace Helpdesk.Application.Abstractions.Auth;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Agent = "Agent";
    public const string Customer = "Customer";

    public static readonly IReadOnlyList<string> All = [Admin, Agent, Customer];

    /// <summary>Admins can do everything agents can.</summary>
    public static bool IsStaff(string? role) => role is Admin or Agent;
}
