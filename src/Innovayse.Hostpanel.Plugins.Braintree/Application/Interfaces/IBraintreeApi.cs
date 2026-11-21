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
    /// <param name="charge">The sale: the nonce, the reference, the amount and what the plugin kept about it.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The transaction Braintree made.</returns>
    /// <exception cref="BraintreeApiException">
    /// Braintree refused the call, could not be reached or sent no transaction.
    /// </exception>
    Task<BraintreeTransaction> ChargeAsync(BraintreeCharge charge, CancellationToken ct);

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
    /// Reads a transaction by its Braintree id, which needs no search and so does not lag behind the charge.
    /// </summary>
    /// <param name="transactionId">The Braintree id of the transaction.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The transaction, or <see langword="null"/> when Braintree knows no object with the id.</returns>
    /// <exception cref="BraintreeApiException">
    /// Braintree refused the call, could not be reached, or answered something that is not a transaction.
    /// </exception>
    Task<BraintreeTransaction?> GetTransactionAsync(string transactionId, CancellationToken ct);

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

    /// <summary>
    /// Reverses a transaction that has not settled yet, which voids it in full.
    /// </summary>
    /// <param name="transactionId">The Braintree id of the transaction.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The Braintree id of the reversed transaction.</returns>
    /// <exception cref="BraintreeApiException">
    /// Braintree refused the call, could not be reached or did not accept the reversal.
    /// </exception>
    Task<string> ReverseAsync(string transactionId, CancellationToken ct);

    /// <summary>
    /// Asks Braintree whether the keys and the environment work.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when Braintree answered the ping.</returns>
    /// <exception cref="BraintreeApiException">
    /// Braintree refused the keys, could not be reached or did not answer the ping.
    /// </exception>
    Task PingAsync(CancellationToken ct);
}
