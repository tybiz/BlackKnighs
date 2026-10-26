using System.ComponentModel;

namespace BlackKnights.Api.Models;

public record ConfirmEmailRequest(
    string Email,
    [property: Description("Code from the confirmation email.")] string Code);
