using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// A Braintree transaction as the plugin needs it, already read from the wire.
/// </summary>
/// <param name="Id">The Braintree id of the transaction; may be <see langword="null"/> in a faulty answer.</param>
/// <param name="OrderId">The order id the transaction carries; the reference of the payment.</param>
/// <param name="Status">The status, <see cref="BraintreeTransactionStatus.Unknown"/> for an undocumented word.</param>
/// <param name="CurrencyCode">The alphabetic currency code of the amount, as Braintree wrote it.</param>
/// <param name="AmountMinor">
/// The amount in minor units, or <see langword="null"/> when the currency is not one the plugin knows or the amount
/// does not read exactly.
/// </param>
/// <param name="Refunds">The refunds made against the transaction; empty when there are none.</param>
internal sealed record BraintreeTransaction(
    string? Id,
    string? OrderId,
    BraintreeTransactionStatus Status,
    string? CurrencyCode,
    long? AmountMinor,
    IReadOnlyList<BraintreeRefund> Refunds)
{
    /// <summary>
    /// Tells whether the transaction is the one of a payment: it carries exactly the reference as its order id.
    /// </summary>
    /// <param name="reference">The reference of the payment.</param>
    /// <returns><see langword="true"/> when the order id is the reference.</returns>
    public bool IsFor(string reference)
    {
        return string.Equals(OrderId, reference, StringComparison.Ordinal);
    }
}
