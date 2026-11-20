using System.Net;
using System.Text;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Application;

/// <summary>
/// What the settings turn on for the checkout page: 3-D Secure, the wallets, the device data and the locale.
/// </summary>
public sealed class BraintreeCheckoutFeaturesTests
{
    /// <summary>
    /// Opens the checkout page of a new payment under some settings.
    /// </summary>
    /// <param name="settings">The settings to replace.</param>
    /// <param name="language">The language of the call.</param>
    /// <returns>The text of the page.</returns>
    private static async Task<string> PageAsync(IReadOnlyDictionary<string, string?>? settings, string language = "en")
    {
        var harness = new GatewayHarness(settings);
        var reference = (await harness.CreatePaymentAsync(1050)).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.CreateClientToken, HttpStatusCode.OK, BraintreeSamples.ClientToken());
        var call = new PluginCall
        {
            Area = PluginArea.Callback,
            Method = PluginRouteMethod.Get,
            Route = BraintreeRoutes.CheckoutRoute,
            Language = language,
            Caller = new PluginCaller { UserRef = "anonymous" },
            Host = new FakePluginHost(),
            Store = new InMemoryPluginStore(),
            Query = new Dictionary<string, IReadOnlyList<string>> { [BraintreeRoutes.OrderParameter] = [reference] },
        };

        var reply = await harness.Gateway.HandleAsync(call, CancellationToken.None);

        return Encoding.UTF8.GetString(reply.RawBody.Span);
    }

    /// <summary>
    /// Reads the Drop-in options out of the encoded attribute of a page.
    /// </summary>
    /// <param name="page">The text of the page.</param>
    /// <returns>The options as a document the test disposes.</returns>
    private static JsonDocument OptionsOf(string page)
    {
        const string marker = "data-options=\"";
        var start = page.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        var end = page.IndexOf('"', start);
        return JsonDocument.Parse(WebUtility.HtmlDecode(page[start..end]));
    }

    /// <summary>
    /// With no feature turned on the options are empty and the Google Pay script is not loaded.
    /// </summary>
    [Fact]
    public async Task Page_NoFeatureOn_HasNoOptionsAndNoGooglePayScript()
    {
        var page = await PageAsync(null);

        using var options = OptionsOf(page);
        Assert.Equal("en_US", options.RootElement.GetProperty("locale").GetString());
        Assert.Single(options.RootElement.EnumerateObject());
        Assert.DoesNotContain(BraintreeDropIn.GooglePayScriptUrl, page, StringComparison.Ordinal);
    }

    /// <summary>
    /// Every switch of the settings reaches the options with the amount of the payment.
    /// </summary>
    [Fact]
    public async Task Page_EverySwitchOn_ReachesTheOptionsWithTheAmount()
    {
        var page = await PageAsync(
            new Dictionary<string, string?>
            {
                [BraintreeConfigKeys.ThreeDSecure] = "true",
                [BraintreeConfigKeys.PayPal] = "true",
                [BraintreeConfigKeys.GooglePay] = "true",
                [BraintreeConfigKeys.GooglePayMerchantId] = "merchant-0001",
                [BraintreeConfigKeys.DeviceData] = "true",
            });

        using var options = OptionsOf(page);
        var root = options.RootElement;
        Assert.Equal("10.50", root.GetProperty("threeDSecure").GetProperty("amount").GetString());
        Assert.Equal("10.50", root.GetProperty("paypal").GetProperty("amount").GetString());
        Assert.Equal("USD", root.GetProperty("paypal").GetProperty("currency").GetString());
        Assert.Equal("merchant-0001", root.GetProperty("googlePay").GetProperty("merchantId").GetString());
        Assert.True(root.GetProperty("dataCollector").GetProperty("kount").GetBoolean());
        Assert.Contains(BraintreeDropIn.GooglePayScriptUrl, page, StringComparison.Ordinal);
    }

    /// <summary>
    /// A switch is on only for the word true: anything else leaves the feature off.
    /// </summary>
    /// <param name="value">The value of the setting.</param>
    [Theory]
    [InlineData("false")]
    [InlineData("")]
    [InlineData("yes")]
    [InlineData("1")]
    public async Task Page_SwitchNotTrue_LeavesTheFeatureOff(string value)
    {
        var page = await PageAsync(new Dictionary<string, string?> { [BraintreeConfigKeys.ThreeDSecure] = value });

        using var options = OptionsOf(page);
        Assert.False(options.RootElement.TryGetProperty("threeDSecure", out _));
    }

    /// <summary>
    /// The language of the call picks the locale of Drop-in.
    /// </summary>
    [Fact]
    public async Task Page_RussianCall_AsksDropInForTheRussianLocale()
    {
        var page = await PageAsync(null, "ru");

        using var options = OptionsOf(page);
        Assert.Equal("ru_RU", options.RootElement.GetProperty("locale").GetString());
    }
}
