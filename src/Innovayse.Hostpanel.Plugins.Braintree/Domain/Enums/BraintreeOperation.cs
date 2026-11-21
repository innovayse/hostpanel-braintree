namespace Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;

/// <summary>
/// The calls this plugin makes to Braintree, named in log lines and error messages. Values start at 1.
/// </summary>
internal enum BraintreeOperation
{
    /// <summary>
    /// Creates the client token that mounts Drop-in in the payer's browser.
    /// </summary>
    CreateClientToken = 1,

    /// <summary>
    /// Charges a payment method nonce.
    /// </summary>
    ChargePaymentMethod = 2,

    /// <summary>
    /// Looks a transaction up by the order id the plugin gave it.
    /// </summary>
    FindTransaction = 3,

    /// <summary>
    /// Refunds a settled transaction.
    /// </summary>
    RefundTransaction = 4,

    /// <summary>
    /// Reverses a transaction that has not settled, which voids it.
    /// </summary>
    ReverseTransaction = 5,

    /// <summary>
    /// Asks Braintree whether the keys and the environment work.
    /// </summary>
    Ping = 6,

    /// <summary>
    /// Reads one transaction by the Braintree id of the transaction.
    /// </summary>
    GetTransaction = 7,
}
