using FluentValidation;

namespace BlackKnights.Application.Features.Users.Commands;

public static class PasswordRules
{
    public static IRuleBuilderOptions<T, string?> StrongPassword<T>(this IRuleBuilder<T, string?> rule)
    {
        return rule.MinimumLength(8).MaximumLength(32)
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter")
            .Matches("[0-9]").WithMessage("Password must contain at least one number")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character");
    }
}
