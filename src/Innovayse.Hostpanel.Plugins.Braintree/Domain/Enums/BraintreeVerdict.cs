namespace Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;

/// <summary>
/// What a transaction status means for the payment it belongs to. Values start at 1.
/// </summary>
internal enum BraintreeVerdict
{
    /// <summary>
    /// The money was taken.
    /// </summary>
    Paid = 1,

    /// <summary>
    /// The payment failed for good.
    /// </summary>
    Declined = 2,

    /// <summary>
    /// Nothing is final yet, or the status is not one the plugin knows.
    /// </summary>
    Pending = 3,
}
