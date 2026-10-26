using System.ComponentModel;

namespace BlackKnights.Api.Models;

public record ConfirmEmailChangeRequest(
    [property: Description("Code sent to the new email address.")] string Code);
