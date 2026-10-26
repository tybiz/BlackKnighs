namespace BlackKnights.Application.Interfaces;

/// <summary>Generates verification codes.</summary>
public interface IVerificationCodeGenerator
{
    /// <summary>Generates a numeric code.</summary>
    /// <param name="length">Number of digits, from 4 to 9.</param>
    /// <returns>The code, padded with leading zeros.</returns>
    string Generate(int length = 6);
}
