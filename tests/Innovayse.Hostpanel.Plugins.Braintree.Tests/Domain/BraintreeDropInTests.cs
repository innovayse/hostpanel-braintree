using Innovayse.Hostpanel.Plugins.Braintree.Domain;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// The pinned Drop-in version: one place holds it, and a move of it is a deliberate change that fails here first.
/// </summary>
public sealed class BraintreeDropInTests
{
    /// <summary>
    /// The version the plugin is pinned to. Changing it means reading the Drop-in release notes, running a sandbox
    /// payment of every method the settings turn on, and updating this test together with the changelog.
    /// </summary>
    private const string PinnedVersion = "1.43.0";

    /// <summary>
    /// The version is the pinned one.
    /// </summary>
    [Fact]
    public void Version_ThePinnedVersion_IsTheDeliberateOne()
    {
        Assert.Equal(PinnedVersion, BraintreeDropIn.Version);
    }

    /// <summary>
    /// The script address is built from the version, over https, from Braintree's own script host.
    /// </summary>
    [Fact]
    public void ScriptUrl_TheAddress_IsBuiltFromTheVersion()
    {
        var address = new Uri(BraintreeDropIn.ScriptUrl);

        Assert.Equal(Uri.UriSchemeHttps, address.Scheme);
        Assert.Equal("js.braintreegateway.com", address.Host);
        Assert.Equal($"/web/dropin/{PinnedVersion}/js/dropin.min.js", address.AbsolutePath);
    }

    /// <summary>
    /// The Google Pay script is Google's own, over https.
    /// </summary>
    [Fact]
    public void GooglePayScriptUrl_TheAddress_IsGooglesOwnScriptOverHttps()
    {
        var address = new Uri(BraintreeDropIn.GooglePayScriptUrl);

        Assert.Equal(Uri.UriSchemeHttps, address.Scheme);
        Assert.Equal("pay.google.com", address.Host);
    }
}
