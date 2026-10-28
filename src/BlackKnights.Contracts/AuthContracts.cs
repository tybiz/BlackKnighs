using System.ComponentModel;

namespace BlackKnights.Contracts;

// REST auth messages (/auth, /users/me).

public record RegisterRequest(string Username, string Email, string Password);

public record LoginRequest(string Email, string Password);

public record ConfirmEmailRequest(
    string Email,
    [property: Description("Code from the confirmation email.")] string Code);

public record RefreshTokenRequest(string RefreshToken);

public record LogoutRequest(string RefreshToken);

public record AuthResponse(string AccessToken, string RefreshToken);

public record UserResponse(string Username, string Email);

/// <summary>Body of every error response.</summary>
public record ErrorResponse(
    [property: Description("Human-readable message.")] string Error,
    [property: Description("Machine-readable code, e.g. `email_not_confirmed`. Null when not set.")] string? Code,
    [property: Description("Validation messages. Only set when `code` is `validation_failed`.")] IReadOnlyList<string>? Errors = null);
