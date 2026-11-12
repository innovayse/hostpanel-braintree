namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// The currencies this plugin charges in. Braintree takes and reports an amount as decimal text, so the plugin keeps
/// every amount as a whole number of minor units and converts in one place, <see cref="BraintreeAmounts"/>. The list
/// holds currencies whose ISO 4217 exponent is the number of digits Braintree writes.
/// </summary>
internal static class BraintreeCurrencies
{
    /// <summary>
    /// The currencies the plugin offers, with their ISO 4217 numeric codes and exponents.
    /// </summary>
    private static readonly BraintreeCurrency[] Supported =
    [
        new("AUD", "036", 2),
        new("BRL", "986", 2),
        new("CAD", "124", 2),
        new("CHF", "756", 2),
        new("CZK", "203", 2),
        new("DKK", "208", 2),
        new("EUR", "978", 2),
        new("GBP", "826", 2),
        new("HKD", "344", 2),
        new("ILS", "376", 2),
        new("JPY", "392", 0),
        new("MXN", "484", 2),
        new("NOK", "578", 2),
        new("NZD", "554", 2),
        new("PLN", "985", 2),
        new("SEK", "752", 2),
        new("SGD", "702", 2),
        new("THB", "764", 2),
        new("USD", "840", 2),
        new("ZAR", "710", 2),
    ];

    /// <summary>
    /// Gets every currency the plugin offers.
    /// </summary>
    public static IReadOnlyList<BraintreeCurrency> All => Supported;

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
