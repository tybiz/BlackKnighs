using System.ComponentModel;

namespace BlackKnights.Api.Models;

public record ResetPasswordRequest(
    string Email,
    [property: Description("Code from the password reset email.")] string Code,
    string NewPassword);
