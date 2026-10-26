namespace BlackKnights.Domain.Exceptions;

public class ForbiddenException(string message, string? code = null) : DomainException(message, code);
