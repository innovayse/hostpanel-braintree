using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Infrastructure;

/// <summary>
/// The options of the API client.
/// </summary>
public sealed class BraintreeClientOptionsTests
{
    /// <summary>
    /// The text of the options never holds a key.
    /// </summary>
    [Fact]
    public void ToString_TheOptions_MaskBothKeys()
    {
        var options = new BraintreeClientOptions(
            BraintreeMode.Live, GatewayHarness.PublicKey, GatewayHarness.PrivateKey, "acme");

        var text = options.ToString();

        Assert.DoesNotContain(GatewayHarness.PublicKey, text, StringComparison.Ordinal);
        Assert.DoesNotContain(GatewayHarness.PrivateKey, text, StringComparison.Ordinal);
        Assert.Contains("***", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// A key that cannot be sent as it is, is refused with a typed reason that does not repeat it.
    /// </summary>
    [Fact]
    public void Constructor_UnsendableKey_IsRefusedWithoutRepeatingIt()
    {
        var refusal = Assert.Throws<BraintreeRefusalException>(
            () => new BraintreeClientOptions(BraintreeMode.Sandbox, "bad:key", GatewayHarness.PrivateKey, null));

        Assert.Equal(BraintreeFailureKind.SettingInvalid, refusal.Kind);
        Assert.DoesNotContain("bad:key", refusal.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A descriptor name Braintree would not accept is refused with a typed reason that does not repeat it.
    /// </summary>
    [Fact]
    public void Constructor_BadDescriptorName_IsRefusedWithoutRepeatingIt()
    {
        var refusal = Assert.Throws<BraintreeRefusalException>(
            () => new BraintreeClientOptions(
                BraintreeMode.Sandbox, GatewayHarness.PublicKey, GatewayHarness.PrivateKey, null, "no star here"));

        Assert.Equal(BraintreeFailureKind.SettingInvalid, refusal.Kind);
        Assert.DoesNotContain("no star here", refusal.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A descriptor name that is well formed is kept, and none means the descriptor of the account.
    /// </summary>
    [Fact]
    public void Constructor_DescriptorName_IsKeptOrNull()
    {
        var named = new BraintreeClientOptions(
            BraintreeMode.Sandbox, GatewayHarness.PublicKey, GatewayHarness.PrivateKey, null, "ACME*HOSTING");
        var unnamed = new BraintreeClientOptions(
            BraintreeMode.Sandbox, GatewayHarness.PublicKey, GatewayHarness.PrivateKey, null);

        Assert.Equal("ACME*HOSTING", named.DescriptorName);
        Assert.Null(unnamed.DescriptorName);
    }
}
