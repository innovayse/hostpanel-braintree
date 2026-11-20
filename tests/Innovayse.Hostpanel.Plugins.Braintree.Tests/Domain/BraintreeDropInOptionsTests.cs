using System.Text.Json;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// The options handed to Drop-in: each feature adds its own member with the amount of the payment, and nothing else is
/// added.
/// </summary>
public sealed class BraintreeDropInOptionsTests
{
    /// <summary>
    /// The dollar.
    /// </summary>
    private static readonly BraintreeCurrency Dollar = new("USD", "840", 2);

    /// <summary>
    /// The yen, which has no decimals.
    /// </summary>
    private static readonly BraintreeCurrency Yen = new("JPY", "392", 0);

    /// <summary>
    /// Every feature off.
    /// </summary>
    private static readonly BraintreeCheckoutFeatures Off = new(false, false, false, null, false);

    /// <summary>
    /// Builds the options and reads them back.
    /// </summary>
    /// <param name="features">What is turned on.</param>
    /// <param name="amountMinor">The amount in minor units.</param>
    /// <param name="currency">The currency.</param>
    /// <param name="language">The language of the call.</param>
    /// <returns>The options as a document the test disposes.</returns>
    private static JsonDocument Build(
        BraintreeCheckoutFeatures features,
        long amountMinor = 1050,
        BraintreeCurrency? currency = null,
        string language = "hy")
    {
        return JsonDocument.Parse(BraintreeDropInOptions.Build(features, amountMinor, currency ?? Dollar, language));
    }

    /// <summary>
    /// With nothing turned on and a language Drop-in has no translation for, the options are empty, so the payer sees
    /// the card form of Drop-in as it is.
    /// </summary>
    [Fact]
    public void Build_NothingTurnedOn_IsAnEmptyObject()
    {
        using var options = Build(Off);

        Assert.Empty(options.RootElement.EnumerateObject());
    }

    /// <summary>
    /// 3-D Secure carries the amount of the invoice, written with the decimals of the currency.
    /// </summary>
    [Fact]
    public void Build_ThreeDSecure_CarriesTheAmount()
    {
        using var options = Build(Off with { ThreeDSecure = true });

        Assert.Equal("10.50", options.RootElement.GetProperty("threeDSecure").GetProperty("amount").GetString());
        Assert.Single(options.RootElement.EnumerateObject());
    }

    /// <summary>
    /// A currency with no decimals writes a whole amount.
    /// </summary>
    [Fact]
    public void Build_ThreeDSecureInYen_CarriesAWholeAmount()
    {
        using var options = Build(Off with { ThreeDSecure = true }, 1050, Yen);

        Assert.Equal("1050", options.RootElement.GetProperty("threeDSecure").GetProperty("amount").GetString());
    }

    /// <summary>
    /// PayPal is a one time checkout of the amount in the currency.
    /// </summary>
    [Fact]
    public void Build_PayPal_IsACheckoutOfTheAmountInTheCurrency()
    {
        using var options = Build(Off with { PayPal = true });

        var paypal = options.RootElement.GetProperty("paypal");
        Assert.Equal("checkout", paypal.GetProperty("flow").GetString());
        Assert.Equal("10.50", paypal.GetProperty("amount").GetString());
        Assert.Equal("USD", paypal.GetProperty("currency").GetString());
    }

    /// <summary>
    /// Google Pay carries the final price and the currency, and the merchant id only when one is set.
    /// </summary>
    /// <param name="merchantId">The merchant id, or <see langword="null"/> for none.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("BCR2DN4T-merchant")]
    public void Build_GooglePay_CarriesThePriceAndTheMerchantIdWhenSet(string? merchantId)
    {
        using var options = Build(Off with { GooglePay = true, GooglePayMerchantId = merchantId });

        var googlePay = options.RootElement.GetProperty("googlePay");
        var info = googlePay.GetProperty("transactionInfo");
        Assert.Equal(2, googlePay.GetProperty("googlePayVersion").GetInt32());
        Assert.Equal("FINAL", info.GetProperty("totalPriceStatus").GetString());
        Assert.Equal("10.50", info.GetProperty("totalPrice").GetString());
        Assert.Equal("USD", info.GetProperty("currencyCode").GetString());
        Assert.Equal(merchantId, googlePay.TryGetProperty("merchantId", out var found) ? found.GetString() : null);
    }

    /// <summary>
    /// Collecting device data turns on the data collector of Drop-in.
    /// </summary>
    [Fact]
    public void Build_DeviceData_TurnsOnTheDataCollector()
    {
        using var options = Build(Off with { CollectDeviceData = true });

        Assert.True(options.RootElement.GetProperty("dataCollector").GetProperty("kount").GetBoolean());
    }

    /// <summary>
    /// The language picks the locale of Drop-in, from its first two letters, and one without a translation sets none.
    /// </summary>
    /// <param name="language">The language of the call.</param>
    /// <param name="expected">The locale, or <see langword="null"/> for none.</param>
    [Theory]
    [InlineData("en", "en_US")]
    [InlineData("ru", "ru_RU")]
    [InlineData("RU-ru", "ru_RU")]
    [InlineData("hy", null)]
    [InlineData("", null)]
    public void Build_Language_PicksTheLocale(string language, string? expected)
    {
        using var options = Build(Off, language: language);

        var found = options.RootElement.TryGetProperty("locale", out var locale);
        Assert.Equal(expected, found ? locale.GetString() : null);
    }

    /// <summary>
    /// The options never hold the authorization or the container: the fixed script of the page adds them.
    /// </summary>
    [Fact]
    public void Build_EveryFeatureOn_NeverHoldsTheAuthorizationOrTheContainer()
    {
        using var options = Build(new BraintreeCheckoutFeatures(true, true, true, "merchant", true), language: "en");

        Assert.False(options.RootElement.TryGetProperty("authorization", out _));
        Assert.False(options.RootElement.TryGetProperty("container", out _));
    }
}
