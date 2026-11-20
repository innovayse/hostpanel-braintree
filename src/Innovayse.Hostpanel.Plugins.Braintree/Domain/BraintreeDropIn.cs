namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// The one place the version of Braintree's Drop-in and the addresses of its scripts are written. The checkout page
/// loads exactly this version and the manifest lists its origin, so a bump changes <see cref="Version"/> only and a
/// test pins it. Bumping is deliberate: change the constant, read the Drop-in release notes, run a sandbox payment of
/// every method the settings turn on, and record the move in <c>CHANGELOG.md</c>.
/// </summary>
internal static class BraintreeDropIn
{
    /// <summary>
    /// The released Drop-in version the page loads. Braintree publishes no integrity hash for the script, so the
    /// version is the pin.
    /// </summary>
    public const string Version = "1.43.0";

    /// <summary>
    /// The address of the Drop-in script of <see cref="Version"/>.
    /// </summary>
    public const string ScriptUrl = "https://js.braintreegateway.com/web/dropin/" + Version + "/js/dropin.min.js";

    /// <summary>
    /// The address of the Google Pay script, which Drop-in needs on the page before it can offer Google Pay.
    /// </summary>
    public const string GooglePayScriptUrl = "https://pay.google.com/gp/p/js/pay.js";
}
