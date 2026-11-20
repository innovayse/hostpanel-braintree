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

    /// <summary>
    /// <c>true</c> to ask Drop-in for a 3-D Secure check of the card.
    /// </summary>
    public const string ThreeDSecure = "three_d_secure";

    /// <summary>
    /// <c>true</c> to offer PayPal in Drop-in.
    /// </summary>
    public const string PayPal = "paypal";

    /// <summary>
    /// <c>true</c> to offer Google Pay in Drop-in.
    /// </summary>
    public const string GooglePay = "google_pay";

    /// <summary>
    /// The Google Pay merchant id; empty in the sandbox.
    /// </summary>
    public const string GooglePayMerchantId = "google_pay_merchant_id";

    /// <summary>
    /// <c>true</c> to collect the payer's device data for the fraud tools.
    /// </summary>
    public const string DeviceData = "device_data";

    /// <summary>
    /// The statement descriptor name of a charge, a company part, a star and a product part; empty for the default.
    /// </summary>
    public const string DescriptorName = "descriptor_name";
}
