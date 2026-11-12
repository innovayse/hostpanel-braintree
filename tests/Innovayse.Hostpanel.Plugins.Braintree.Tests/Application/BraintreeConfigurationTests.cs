using Hostpanel.Sdk.Plugins.Payment;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Application;

/// <summary>
/// Reading the settings: a missing or unusable one is refused with a typed reason, and the currency is the host's.
/// </summary>
public sealed class BraintreeConfigurationTests
{
    /// <summary>
    /// The currency the host offers the gateway for is the numeric code of the configured one.
    /// </summary>
    [Fact]
    public void CurrencyCode_Configured_IsTheNumericCode()
    {
        var harness = new GatewayHarness(new Dictionary<string, string?> { [BraintreeConfigKeys.Currency] = "EUR" });

        Assert.Equal("978", harness.Gateway.CurrencyCode);
        Assert.True(((IPaymentPlugin)harness.Gateway).AcceptsCurrency("978"));
        Assert.False(((IPaymentPlugin)harness.Gateway).AcceptsCurrency("840"));
    }

    /// <summary>
    /// An empty currency setting means dollars, the default of the manifest.
    /// </summary>
    [Fact]
    public void CurrencyCode_NotSet_IsDollars()
    {
        var harness = new GatewayHarness(new Dictionary<string, string?> { [BraintreeConfigKeys.Currency] = null });

        Assert.Equal("840", harness.Gateway.CurrencyCode);
    }

    /// <summary>
    /// A currency the plugin does not offer is refused, and so is a code in another case.
    /// </summary>
    /// <param name="currency">The setting.</param>
    [Theory]
    [InlineData("XXX")]
    [InlineData("usd")]
    public void CurrencyCode_NotOffered_IsRefused(string currency)
    {
        var harness = new GatewayHarness(new Dictionary<string, string?> { [BraintreeConfigKeys.Currency] = currency });

        var refusal = Assert.Throws<BraintreeRefusalException>(() => harness.Gateway.CurrencyCode);

        Assert.Equal(BraintreeFailureKind.UnsupportedCurrency, refusal.Kind);
    }

    /// <summary>
    /// A setting the plugin cannot work without is refused with its name, and never with a key.
    /// </summary>
    /// <param name="key">The setting to remove.</param>
    [Theory]
    [InlineData(BraintreeConfigKeys.PublicKey)]
    [InlineData(BraintreeConfigKeys.PrivateKey)]
    public async Task Status_RequiredSettingMissing_RefusesWithTheNameAndNoKey(string key)
    {
        var harness = new GatewayHarness(new Dictionary<string, string?> { [key] = " " });

        var refusal = await Assert.ThrowsAsync<BraintreeRefusalException>(
            () => harness.Gateway.GetStatusAsync("INV-1001.AbCdEfGhIjKlMnOpQrSt-_", CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.SettingMissing, refusal.Kind);
        Assert.Contains(key, refusal.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(GatewayHarness.PrivateKey, refusal.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A key that cannot be sent as it is, and a mode that is not one of the two words, are refused.
    /// </summary>
    /// <param name="key">The setting.</param>
    /// <param name="value">The value.</param>
    /// <param name="expectedName">The name of the reason.</param>
    [Theory]
    [InlineData(BraintreeConfigKeys.PrivateKey, "a:b", nameof(BraintreeFailureKind.SettingInvalid))]
    [InlineData(BraintreeConfigKeys.PublicKey, "a b", nameof(BraintreeFailureKind.SettingInvalid))]
    [InlineData(BraintreeConfigKeys.MerchantAccountId, "a:b", nameof(BraintreeFailureKind.SettingInvalid))]
    [InlineData(BraintreeConfigKeys.Mode, "production", nameof(BraintreeFailureKind.SettingInvalid))]
    public async Task Status_UnusableSetting_IsRefused(string key, string value, string expectedName)
    {
        var harness = new GatewayHarness(new Dictionary<string, string?> { [key] = value });

        var refusal = await Assert.ThrowsAsync<BraintreeRefusalException>(
            () => harness.Gateway.GetStatusAsync("INV-1001.AbCdEfGhIjKlMnOpQrSt-_", CancellationToken.None));

        Assert.Equal(Enum.Parse<BraintreeFailureKind>(expectedName), refusal.Kind);
        Assert.DoesNotContain(value, refusal.Message, StringComparison.Ordinal);
    }
}
