using System.ComponentModel;

namespace BlackKnights.Api.Models;

public record UpdateUserRequest(
    [property: Description("New username. Leave null to keep it.")] string? Username = null,
    [property: Description("New email. Applied only after confirming the code sent to it.")] string? Email = null,
    [property: Description("Current password. Required for every change.")] string? OldPassword = null,
    [property: Description("New password. Leave null to keep it.")] string? NewPassword = null);
