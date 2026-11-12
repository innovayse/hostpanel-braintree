using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// The one place an amount changes between the whole minor units the host and the plugin use and the decimal text
/// Braintree writes, such as <c>12.50</c>. Nothing is rounded: a text that does not fit the currency exactly is not an
/// amount.
/// </summary>
internal static class BraintreeAmounts
{
    /// <summary>
    /// Writes an amount the way Braintree reads it.
    /// </summary>
    /// <param name="amountMinor">The amount in minor units; not negative.</param>
    /// <param name="currency">The currency the amount is in.</param>
    /// <returns>The decimal text, with exactly as many digits after the point as the currency has.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="amountMinor"/> is negative.</exception>
    public static string ToText(long amountMinor, BraintreeCurrency currency)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amountMinor);
        if (currency.Exponent == 0)
        {
            return amountMinor.ToString(CultureInfo.InvariantCulture);
        }

        var divisor = (long)Math.Pow(10, currency.Exponent);
        var whole = (amountMinor / divisor).ToString(CultureInfo.InvariantCulture);
        var fraction = (amountMinor % divisor).ToString(CultureInfo.InvariantCulture)
            .PadLeft(currency.Exponent, '0');
        return whole + "." + fraction;
    }

    /// <summary>
    /// Reads an amount Braintree wrote.
    /// </summary>
    /// <param name="text">The decimal text, for example <c>12.50</c>; may be <see langword="null"/>.</param>
    /// <param name="currency">The currency the amount is in.</param>
    /// <returns>
    /// The amount in minor units, or <see langword="null"/> when the text is not plain digits with at most the
    /// currency's number of decimals, or does not fit a 64 bit number.
    /// </returns>
    public static long? TryParseMinor(string? text, BraintreeCurrency currency)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        var point = text.IndexOf('.');
        var whole = point < 0 ? text : text[..point];
        var fraction = point < 0 ? string.Empty : text[(point + 1)..];
        if (whole.Length == 0 || fraction.Length > currency.Exponent || (point >= 0 && fraction.Length == 0))
        {
            return null;
        }

        var digits = whole + fraction.PadRight(currency.Exponent, '0');
        return long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var minor) ? minor : null;
    }
}
