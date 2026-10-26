namespace BlackKnights.Domain.Exceptions;

public class BadRequestException(string message, string? code = null) : DomainException(message, code);
