namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// The currencies this plugin charges in. Braintree takes and reports an amount as decimal text, so the plugin keeps
/// every amount as a whole number of minor units and converts it with the SDK's <c>PluginMoney</c>. The list holds
/// currencies whose ISO 4217 minor unit is the number of digits Braintree writes.
/// </summary>
internal static class BraintreeCurrencies
{
    /// <summary>
    /// The currencies the plugin offers, with their ISO 4217 numeric codes.
    /// </summary>
    private static readonly BraintreeCurrency[] Supported =
    [
        new("AUD", "036"),
        new("BRL", "986"),
        new("CAD", "124"),
        new("CHF", "756"),
        new("CZK", "203"),
        new("DKK", "208"),
        new("EUR", "978"),
        new("GBP", "826"),
        new("HKD", "344"),
        new("ILS", "376"),
        new("JPY", "392"),
        new("MXN", "484"),
        new("NOK", "578"),
        new("NZD", "554"),
        new("PLN", "985"),
        new("SEK", "752"),
        new("SGD", "702"),
        new("THB", "764"),
        new("USD", "840"),
        new("ZAR", "710"),
    ];

    /// <summary>
    /// Finds a currency by its alphabetic code.
    /// </summary>
    /// <param name="alpha">The code, exactly as Braintree writes it; may be <see langword="null"/>.</param>
    /// <returns>The currency, or <see langword="null"/> when this plugin does not charge in it.</returns>
    public static BraintreeCurrency? FromAlpha(string? alpha)
    {
        return Supported.FirstOrDefault(c => string.Equals(c.Alpha, alpha, StringComparison.Ordinal));
    }
}
