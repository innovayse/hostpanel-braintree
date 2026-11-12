namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// The one place the legacy code of a Braintree error is checked before it is logged, put in an exception message or
/// acted on. A code is kept only when it is short and made of plain token characters, because the body it comes from is
/// untrusted. Only the codes of the table below are ever read as a refusal of the payer's payment method; any other
/// code, documented or not, leaves the outcome unknown and the call throws.
/// </summary>
internal static class BraintreeErrorCodes
{
    /// <summary>
    /// The most characters a kept error code has. Braintree's legacy codes are five digits; this leaves room and no
    /// more.
    /// </summary>
    public const int MaxLength = 16;

    /// <summary>
    /// The code that says a payment method nonce was already used.
    /// </summary>
    public const string NonceAlreadyUsed = "91564";

    /// <summary>
    /// The code that says a payment method nonce is unknown or has expired.
    /// </summary>
    public const string NonceUnknownOrExpired = "91565";

    /// <summary>
    /// Keeps an error code that is safe to show.
    /// </summary>
    /// <param name="raw">The code as Braintree's body wrote it; may be <see langword="null"/>.</param>
    /// <returns>
    /// The code when it is 1 to <see cref="MaxLength"/> ASCII letters, digits, hyphens, underscores or dots; otherwise
    /// <see langword="null"/>, so the error class alone is reported.
    /// </returns>
    public static string? Read(string? raw)
    {
        return raw is { Length: > 0 and <= MaxLength } && raw.All(IsTokenCharacter) ? raw : null;
    }

    /// <summary>
    /// Tells whether a code says the payer's payment method nonce cannot be charged, which is the payer's payment
    /// failing and not an unknown outcome.
    /// </summary>
    /// <param name="code">The code kept by <see cref="Read"/>; may be <see langword="null"/>.</param>
    /// <returns><see langword="true"/> for a nonce that was already used, is unknown or has expired.</returns>
    public static bool IsNonceRefusal(string? code)
    {
        return code is NonceAlreadyUsed or NonceUnknownOrExpired;
    }

    /// <summary>
    /// Tells whether a character may appear in a kept error code.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for an ASCII letter or digit, a hyphen, an underscore or a dot.</returns>
    private static bool IsTokenCharacter(char character)
    {
        return character is (>= '0' and <= '9') or (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or '-' or '_' or '.';
    }
}
