using System.Text.Json;
using Hostpanel.Sdk.Plugins.Payment;

namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// Builds the options the checkout page hands to Drop-in, as JSON. The authorization and the container are not here:
/// the fixed script of the page adds them, so the token never travels in this text. Every value is written by the
/// serializer, never by hand, so no value can change the shape of the options.
/// </summary>
internal static class BraintreeDropInOptions
{
    /// <summary>
    /// The flow PayPal is asked for: a one time payment of a fixed amount.
    /// </summary>
    private const string PayPalFlow = "checkout";

    /// <summary>
    /// The Google Pay API version Drop-in is configured for.
    /// </summary>
    private const int GooglePayVersion = 2;

    /// <summary>
    /// The price status of a Google Pay payment whose amount will not change.
    /// </summary>
    private const string FinalPriceStatus = "FINAL";

    /// <summary>
    /// The Drop-in locales for the host languages Drop-in has a translation for, by language code.
    /// </summary>
    private static readonly Dictionary<string, string> Locales = new()
    {
        ["en"] = "en_US",
        ["ru"] = "ru_RU",
    };

    /// <summary>
    /// Builds the options for one payment.
    /// </summary>
    /// <param name="features">What the administrator turned on.</param>
    /// <param name="amountMinor">The amount of the payment, in minor units.</param>
    /// <param name="currency">The currency of the amount.</param>
    /// <param name="language">The language of the host call, for example <c>ru</c> or <c>ru-RU</c>.</param>
    /// <returns>The options as JSON text.</returns>
    public static string Build(
        BraintreeCheckoutFeatures features, long amountMinor, BraintreeCurrency currency, string language)
    {
        var amount = PluginMoney.ToDecimalText(amountMinor, currency.Numeric);
        var options = new Dictionary<string, object>();
        if (LocaleOf(language) is { } locale)
        {
            options["locale"] = locale;
        }

        if (features.ThreeDSecure)
        {
            options["threeDSecure"] = new { amount };
        }

        if (features.PayPal)
        {
            options["paypal"] = new { flow = PayPalFlow, amount, currency = currency.Alpha };
        }

        if (features.GooglePay)
        {
            options["googlePay"] = GooglePay(features.GooglePayMerchantId, amount, currency);
        }

        if (features.CollectDeviceData)
        {
            options["dataCollector"] = new { kount = true };
        }

        return JsonSerializer.Serialize(options);
    }

    /// <summary>
    /// Builds the Google Pay options.
    /// </summary>
    /// <param name="merchantId">The Google Pay merchant id, or <see langword="null"/> for none.</param>
    /// <param name="amount">The amount as Braintree writes it.</param>
    /// <param name="currency">The currency of the amount.</param>
    /// <returns>The options object.</returns>
    private static Dictionary<string, object> GooglePay(string? merchantId, string amount, BraintreeCurrency currency)
    {
        var googlePay = new Dictionary<string, object>
        {
            ["googlePayVersion"] = GooglePayVersion,
            ["transactionInfo"] = new
            {
                totalPriceStatus = FinalPriceStatus,
                totalPrice = amount,
                currencyCode = currency.Alpha,
            },
        };
        if (merchantId is not null)
        {
            googlePay["merchantId"] = merchantId;
        }

        return googlePay;
    }

    /// <summary>
    /// Finds the Drop-in locale of a language.
    /// </summary>
    /// <param name="language">The language of the host call; may carry a region.</param>
    /// <returns>The locale, or <see langword="null"/> for a language Drop-in has no translation for.</returns>
    private static string? LocaleOf(string language)
    {
        var code = language.Length >= 2 ? language[..2].ToLowerInvariant() : string.Empty;
        return Locales.TryGetValue(code, out var locale) ? locale : null;
    }
}
