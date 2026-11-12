namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// The payment method nonce the payer's browser brings back from Drop-in. It comes from the payer, so it is untrusted
/// input: it is only ever passed to Braintree as the payment method to charge, never believed for an amount or an
/// order.
/// </summary>
internal static class BraintreeNonces
{
    /// <summary>
    /// The name of the return parameter that carries the nonce.
    /// </summary>
    public const string ParameterName = "payment_method_nonce";

    /// <summary>
    /// The most characters a nonce is accepted with.
    /// </summary>
    public const int MaxLength = 200;

    /// <summary>
    /// Tells whether a text can be a nonce.
    /// </summary>
    /// <param name="value">The text; may be <see langword="null"/>.</param>
    /// <returns>
    /// <see langword="true"/> for 1 to <see cref="MaxLength"/> ASCII letters, digits, hyphens, underscores or dots.
    /// </returns>
    public static bool IsWellFormed(string? value)
    {
        return value is { Length: > 0 and <= MaxLength } && value.All(IsTokenCharacter);
    }

    /// <summary>
    /// Tells whether a character may appear in a nonce.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for an ASCII letter or digit, a hyphen, an underscore or a dot.</returns>
    private static bool IsTokenCharacter(char character)
    {
        return character is (>= '0' and <= '9') or (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or '-' or '_' or '.';
    }
}
