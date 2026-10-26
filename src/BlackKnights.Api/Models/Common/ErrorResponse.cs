using System.ComponentModel;

namespace BlackKnights.Api.Models;

public record ErrorResponse(
    [property: Description("Human-readable message.")] string Error,
    [property: Description("Machine-readable code, e.g. `email_not_confirmed`. Null when not set.")] string? Code,
    [property: Description("Validation messages. Only set when `code` is `validation_failed`.")] IReadOnlyList<string>? Errors = null);
