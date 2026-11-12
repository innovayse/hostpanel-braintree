using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// The small rules of the settings and of the return parameters: the mode, the keys, the nonce, the hosts and the
/// checkout address.
/// </summary>
public sealed class BraintreeSettingsRulesTests
{
    /// <summary>
    /// An empty mode is the sandbox, and the two words read exactly.
    /// </summary>
    [Fact]
    public void Modes_Read_EmptyIsSandboxAndWordsAreExact()
    {
        Assert.Equal(BraintreeMode.Sandbox, BraintreeModes.Read(null));
        Assert.Equal(BraintreeMode.Sandbox, BraintreeModes.Read(string.Empty));
        Assert.Equal(BraintreeMode.Sandbox, BraintreeModes.Read("sandbox"));
        Assert.Equal(BraintreeMode.Live, BraintreeModes.Read("live"));
    }

    /// <summary>
    /// Any other mode is refused, so a typo can never reach live money.
    /// </summary>
    /// <param name="raw">The setting.</param>
    [Theory]
    [InlineData("Live")]
    [InlineData("production")]
    [InlineData(" live")]
    public void Modes_Read_AnythingElseIsRefused(string raw)
    {
        var refusal = Assert.Throws<BraintreeRefusalException>(() => BraintreeModes.Read(raw));

        Assert.Equal(BraintreeFailureKind.SettingInvalid, refusal.Kind);
    }

    /// <summary>
    /// The endpoint of each mode is a fixed https address on a Braintree host.
    /// </summary>
    [Fact]
    public void Hosts_GraphQlEndpoint_IsFixedPerMode()
    {
        Assert.Equal(
            "https://payments.sandbox.braintree-api.com/graphql",
            BraintreeHosts.GraphQlEndpoint(BraintreeMode.Sandbox).AbsoluteUri);
        Assert.Equal(
            "https://payments.braintree-api.com/graphql",
            BraintreeHosts.GraphQlEndpoint(BraintreeMode.Live).AbsoluteUri);
        Assert.Throws<ArgumentOutOfRangeException>(() => BraintreeHosts.GraphQlEndpoint((BraintreeMode)9));
    }

    /// <summary>
    /// A key must be printable ASCII with no colon, so it can be sent as part of a Basic authorization.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="expected">Whether it can be sent.</param>
    [Theory]
    [InlineData("abc123XYZ", true)]
    [InlineData("a:b", false)]
    [InlineData("a b", false)]
    [InlineData("a\nb", false)]
    [InlineData("é", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void ApiKeys_IsWellFormed_Key(string? key, bool expected)
    {
        Assert.Equal(expected, BraintreeApiKeys.IsWellFormed(key));
    }

    /// <summary>
    /// A nonce is a short token of letters, digits, hyphen, underscore and dot.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="expected">Whether it can be a nonce.</param>
    [Theory]
    [InlineData("tokencc_bc_abc123", true)]
    [InlineData("0b6f1c1e-6a4d-4c43-9d53-0a1c7d2e9f10", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("a b", false)]
    [InlineData("a&b=c", false)]
    [InlineData("<x>", false)]
    public void Nonces_IsWellFormed_Value(string? value, bool expected)
    {
        Assert.Equal(expected, BraintreeNonces.IsWellFormed(value));
    }

    /// <summary>
    /// A nonce over the limit is refused.
    /// </summary>
    [Fact]
    public void Nonces_IsWellFormed_TooLongIsRefused()
    {
        Assert.True(BraintreeNonces.IsWellFormed(new string('a', BraintreeNonces.MaxLength)));
        Assert.False(BraintreeNonces.IsWellFormed(new string('a', BraintreeNonces.MaxLength + 1)));
    }

    /// <summary>
    /// The checkout address is on the origin of the return address, whatever path and query that has.
    /// </summary>
    [Fact]
    public void Routes_CheckoutUrl_IsOnTheOriginOfTheReturnAddress()
    {
        var url = BraintreeRoutes.CheckoutUrl(new Uri("https://panel.example.com:8443/a/b?c=d"), "INV-1.x y");

        Assert.Equal(
            "https://panel.example.com:8443/api/plugins/braintree/callback/checkout?order=INV-1.x%20y", url);
    }
}
