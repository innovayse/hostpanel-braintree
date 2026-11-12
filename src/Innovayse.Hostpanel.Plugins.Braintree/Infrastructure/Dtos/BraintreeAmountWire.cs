using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

/// <summary>
/// An amount of money as Braintree writes it.
/// </summary>
/// <param name="Value">The decimal text of the amount, for example <c>12.50</c>.</param>
/// <param name="CurrencyIsoCode">The alphabetic currency code.</param>
internal sealed record BraintreeAmountWire(
    [property: JsonPropertyName("value")] string? Value,
    [property: JsonPropertyName("currencyIsoCode")] string? CurrencyIsoCode);
