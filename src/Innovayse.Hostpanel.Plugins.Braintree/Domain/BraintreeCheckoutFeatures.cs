namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// What the administrator turned on for the checkout page, read from the settings once per request.
/// </summary>
/// <param name="ThreeDSecure">
/// <see langword="true"/> to ask Drop-in for a 3-D Secure check of the card, with the invoice amount.
/// </param>
/// <param name="PayPal"><see langword="true"/> to offer PayPal in Drop-in.</param>
/// <param name="GooglePay"><see langword="true"/> to offer Google Pay in Drop-in.</param>
/// <param name="GooglePayMerchantId">
/// The Google Pay merchant id, or <see langword="null"/> while none is set; Google asks for it in production only.
/// </param>
/// <param name="CollectDeviceData">
/// <see langword="true"/> to collect the payer's device data for the fraud tools and send it with the charge.
/// </param>
internal sealed record BraintreeCheckoutFeatures(
    bool ThreeDSecure, bool PayPal, bool GooglePay, string? GooglePayMerchantId, bool CollectDeviceData);
