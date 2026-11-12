using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// The reference of a payment: the order number the host gave, a dot and a random suffix. It is the gateway order id
/// the host stores, the order id Braintree keeps on the transaction, and the only thing that finds the transaction
/// again. The suffix makes it unguessable, because whoever holds the reference can open the checkout page of the
/// payment, and the order number alone is guessable. The reference is therefore never logged.
/// </summary>
internal static class BraintreeOrderReferences
{
    /// <summary>
    /// The most characters of the order number a reference keeps.
    /// </summary>
    public const int MaxOrderNumberLength = 64;

    /// <summary>
    /// How many characters the random suffix has: 16 random bytes in unpadded base64url.
    /// </summary>
    public const int SuffixLength = 22;

    /// <summary>
    /// The most characters a refund id has.
    /// </summary>
    public const int MaxRefundIdLength = 100;

    /// <summary>
    /// How many random bytes the suffix is made of: 128 bits.
    /// </summary>
    private const int SuffixBytes = 16;

    /// <summary>
    /// The character between the order number and the suffix.
    /// </summary>
    private const char Separator = '.';

    /// <summary>
    /// The character an order number character that is not allowed is replaced with.
    /// </summary>
    private const char Replacement = '-';

    /// <summary>
    /// Makes a fresh random suffix.
    /// </summary>
    /// <returns>The suffix, <see cref="SuffixLength"/> characters of base64url.</returns>
    public static string NewSuffix()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(SuffixBytes))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    /// <summary>
    /// Builds the reference of the payment of an order. The order number is only a label for the merchant, so a
    /// character a reference may not carry becomes a hyphen and a long number is cut.
    /// </summary>
    /// <param name="orderNumber">The host's order number.</param>
    /// <param name="suffix">The random suffix, <see cref="SuffixLength"/> characters of base64url.</param>
    /// <returns>The reference.</returns>
    /// <exception cref="ArgumentException">
    /// The order number is empty, or the suffix is not a well formed suffix.
    /// </exception>
    public static string Create(string orderNumber, string suffix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(orderNumber);
        if (suffix.Length != SuffixLength || !suffix.All(IsTokenCharacter))
        {
            throw new ArgumentException("The suffix is not a well formed suffix.", nameof(suffix));
        }

        var label = new string(
            orderNumber.Take(MaxOrderNumberLength).Select(c => IsTokenCharacter(c) ? c : Replacement).ToArray());
        return label + Separator + suffix;
    }

    /// <summary>
    /// Tells whether a text has the shape of a reference this plugin made.
    /// </summary>
    /// <param name="reference">The text; may be <see langword="null"/>.</param>
    /// <returns><see langword="true"/> for an order label, a dot and a suffix, all of token characters.</returns>
    public static bool IsValid([NotNullWhen(true)] string? reference)
    {
        if (reference is null || reference.Length <= SuffixLength + 1)
        {
            return false;
        }

        var labelLength = reference.Length - SuffixLength - 1;
        return labelLength <= MaxOrderNumberLength
            && reference[labelLength] == Separator
            && reference[..labelLength].All(IsTokenCharacter)
            && reference[(labelLength + 1)..].All(IsTokenCharacter);
    }

    /// <summary>
    /// Tells whether a refund id can be kept at Braintree as the order id of a refund. It is refused, not changed, when
    /// it does not fit, because two different ids that were changed into one would make the second refund look like a
    /// repeat of the first.
    /// </summary>
    /// <param name="refundId">The host's refund id; may be <see langword="null"/>.</param>
    /// <returns>
    /// <see langword="true"/> for 1 to <see cref="MaxRefundIdLength"/> token characters, dots or colons.
    /// </returns>
    public static bool IsValidRefundId(string? refundId)
    {
        return refundId is { Length: > 0 and <= MaxRefundIdLength }
            && refundId.All(c => IsTokenCharacter(c) || c is '.' or ':');
    }

    /// <summary>
    /// Tells whether a character is an ASCII letter or digit, a hyphen or an underscore.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when the character may appear in a reference outside the separator.</returns>
    private static bool IsTokenCharacter(char character)
    {
        return character is (>= '0' and <= '9') or (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or '-' or '_';
    }
}
