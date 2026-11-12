namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// The shape of the two API keys. Braintree's GraphQL API takes them as the user name and password of a Basic
/// authorization, so a key that holds a colon, a space or a control character could not be sent as it is.
/// </summary>
internal static class BraintreeApiKeys
{
    /// <summary>
    /// The most characters a key has; real keys are a few dozen.
    /// </summary>
    public const int MaxLength = 128;

    /// <summary>
    /// Tells whether a key can be sent as it is.
    /// </summary>
    /// <param name="key">The key; may be <see langword="null"/>.</param>
    /// <returns>
    /// <see langword="true"/> for 1 to <see cref="MaxLength"/> printable ASCII characters other than a colon.
    /// </returns>
    public static bool IsWellFormed(string? key)
    {
        return key is { Length: > 0 and <= MaxLength } && key.All(c => c is > ' ' and <= '~' && c != ':');
    }
}
