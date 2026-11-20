using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// What each transaction status means for a payment. The plugin charges a nonce with a sale, so a transaction that was
/// captured is paid even before the money settles; a transaction that was only authorized holds money but takes none,
/// so it is not paid.
/// </summary>
internal static class BraintreeTransactionStatuses
{
    /// <summary>
    /// Tells what a status means for the payment.
    /// </summary>
    /// <param name="status">The status of the transaction.</param>
    /// <returns>
    /// Paid for a captured, settling or settled transaction; declined for one that failed for good; pending for one
    /// that is still moving, merely authorized, awaiting a settlement confirmation that can still fail
    /// (<c>SETTLEMENT_PENDING</c>), or in a status the plugin does not know.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="status"/> is not a defined status.</exception>
    public static BraintreeVerdict VerdictOf(BraintreeTransactionStatus status)
    {
        return status switch
        {
            BraintreeTransactionStatus.SubmittedForSettlement
                or BraintreeTransactionStatus.Settling
                or BraintreeTransactionStatus.Settled
                or BraintreeTransactionStatus.SettlementConfirmed => BraintreeVerdict.Paid,
            BraintreeTransactionStatus.ProcessorDeclined
                or BraintreeTransactionStatus.GatewayRejected
                or BraintreeTransactionStatus.Failed
                or BraintreeTransactionStatus.SettlementDeclined
                or BraintreeTransactionStatus.AuthorizationExpired
                or BraintreeTransactionStatus.Voided => BraintreeVerdict.Declined,
            BraintreeTransactionStatus.Authorizing
                or BraintreeTransactionStatus.Authorized
                or BraintreeTransactionStatus.SettlementPending
                or BraintreeTransactionStatus.Unknown => BraintreeVerdict.Pending,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown Braintree status."),
        };
    }

    /// <summary>
    /// Tells whether a refund can be made against a transaction in this status. Before settlement Braintree wants the
    /// transaction voided instead, which is what <see cref="IsReversible"/> is for, so a part of the charge waits for
    /// settlement.
    /// </summary>
    /// <param name="status">The status of the transaction.</param>
    /// <returns><see langword="true"/> for a transaction that is settling or settled.</returns>
    public static bool IsRefundable(BraintreeTransactionStatus status)
    {
        return status is BraintreeTransactionStatus.Settling
            or BraintreeTransactionStatus.Settled
            or BraintreeTransactionStatus.SettlementConfirmed;
    }

    /// <summary>
    /// Tells whether a transaction in this status can still be voided, which gives the whole charge back before it
    /// settles.
    /// </summary>
    /// <param name="status">The status of the transaction.</param>
    /// <returns>
    /// <see langword="true"/> for a transaction that is authorized, submitted for settlement or waiting for a
    /// settlement confirmation.
    /// </returns>
    public static bool IsReversible(BraintreeTransactionStatus status)
    {
        return status is BraintreeTransactionStatus.Authorized
            or BraintreeTransactionStatus.SubmittedForSettlement
            or BraintreeTransactionStatus.SettlementPending;
    }
}
