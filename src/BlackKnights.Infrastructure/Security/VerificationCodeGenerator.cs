using System.Security.Cryptography;
using BlackKnights.Application.Interfaces;

namespace BlackKnights.Infrastructure.Security;

public sealed class VerificationCodeGenerator : IVerificationCodeGenerator
{
    /// <inheritdoc />
    public string Generate(int length = 6)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(length, 4);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, 9);

        var max = (int)Math.Pow(10, length);
        return RandomNumberGenerator.GetInt32(0, max).ToString($"D{length}");
    }
}
