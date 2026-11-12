namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Configuration;

/// <summary>
/// The setting keys of this plugin, exactly as <c>plugin.json</c> declares them.
/// </summary>
internal static class BraintreeConfigKeys
{
    /// <summary>
    /// The mode, <c>sandbox</c> or <c>live</c>.
    /// </summary>
    public const string Mode = "mode";

    /// <summary>
    /// The alphabetic ISO 4217 currency the plugin charges in.
    /// </summary>
    public const string Currency = "currency";

    /// <summary>
    /// The public API key of the Braintree account.
    /// </summary>
    public const string PublicKey = "public_key";

    /// <summary>
    /// The private API key of the Braintree account; stored encrypted by the host.
    /// </summary>
    public const string PrivateKey = "private_key";

    /// <summary>
    /// The merchant account id the payments are made on; empty for the default merchant account.
    /// </summary>
    public const string MerchantAccountId = "merchant_account_id";
}
