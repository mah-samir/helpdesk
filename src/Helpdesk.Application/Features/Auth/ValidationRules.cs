using FluentValidation;

namespace Helpdesk.Application.Features.Auth;

internal static class ValidationRules
{
    /// <summary>Same rules as the Identity password options, checked early so all errors come back at once.</summary>
    public static IRuleBuilderOptions<T, string> Password<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty()
            .MinimumLength(8)
            .MaximumLength(128)
            .Matches("[A-Z]").WithMessage(_ => Common.Text.Get("password.uppercase", "Password must contain an uppercase letter."))
            .Matches("[a-z]").WithMessage(_ => Common.Text.Get("password.lowercase", "Password must contain a lowercase letter."))
            .Matches("[0-9]").WithMessage(_ => Common.Text.Get("password.digit", "Password must contain a digit."));
}
