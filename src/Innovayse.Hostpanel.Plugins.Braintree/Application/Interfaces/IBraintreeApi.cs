using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Braintree.Application.Interfaces;

/// <summary>
/// The Braintree calls this plugin makes. Every call to the gateway goes through this port.
/// </summary>
internal interface IBraintreeApi
{
    /// <summary>
    /// Creates the client token that mounts Drop-in in the payer's browser.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The client token.</returns>
    /// <exception cref="BraintreeApiException">
    /// Braintree refused the call, could not be reached or sent no token.
    /// </exception>
    Task<string> CreateClientTokenAsync(CancellationToken ct);

    /// <summary>
    /// Charges a payment method nonce once, as a sale that is captured at once.
    /// </summary>
    /// <param name="nonce">The payment method nonce Drop-in produced.</param>
    /// <param name="reference">The reference of the payment, kept on the transaction as its order id.</param>
    /// <param name="amountMinor">The amount to charge, in minor units.</param>
    /// <param name="currency">The currency of the amount.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The transaction Braintree made.</returns>
    /// <exception cref="BraintreeApiException">
    /// Braintree refused the call, could not be reached or sent no transaction.
    /// </exception>
    Task<BraintreeTransaction> ChargeAsync(
        string nonce, string reference, long amountMinor, BraintreeCurrency currency, CancellationToken ct);

    /// <summary>
    /// Looks up the transaction of a payment by its reference.
    /// </summary>
    /// <param name="reference">The reference of the payment.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The transaction, or <see langword="null"/> when none carries the reference.</returns>
    /// <exception cref="BraintreeApiException">
    /// Braintree refused the call, could not be reached, or more than one transaction carries the reference.
    /// </exception>
    Task<BraintreeTransaction?> FindTransactionAsync(string reference, CancellationToken ct);

    /// <summary>
    /// Refunds a settled transaction.
    /// </summary>
    /// <param name="transactionId">The Braintree id of the transaction.</param>
    /// <param name="amountMinor">The amount to refund, in minor units.</param>
    /// <param name="currency">The currency of the transaction.</param>
    /// <param name="refundId">The host's refund id, kept on the refund as its order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The refund Braintree made.</returns>
    /// <exception cref="BraintreeApiException">
    /// Braintree refused the call, could not be reached or sent no refund.
    /// </exception>
    Task<BraintreeRefund> RefundAsync(
        string transactionId, long amountMinor, BraintreeCurrency currency, string refundId, CancellationToken ct);
}
