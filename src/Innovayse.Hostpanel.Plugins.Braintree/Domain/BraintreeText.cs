namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// Text rules shared by the values the plugin sends to Braintree, kept once.
/// </summary>
internal static class BraintreeText
{
    /// <summary>
    /// Cuts a text to a number of characters without splitting a surrogate pair.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <param name="maxLength">The most characters the result may have; at least 1.</param>
    /// <returns>The text, at most <paramref name="maxLength"/> characters long.</returns>
    public static string Truncate(string value, int maxLength)
    {
        if (value.Length <= maxLength)
        {
            return value;
        }

        var length = char.IsHighSurrogate(value[maxLength - 1]) ? maxLength - 1 : maxLength;
        return value[..length];
    }
}
