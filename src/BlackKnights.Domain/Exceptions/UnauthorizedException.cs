namespace BlackKnights.Domain.Exceptions;

public class UnauthorizedException(string message, string? code = null) : DomainException(message, code);
