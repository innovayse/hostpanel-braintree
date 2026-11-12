using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Payment;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Braintree.Application;

/// <summary>
/// Turns a Braintree transaction into the status the host understands. Every status handed to the host is built here.
/// </summary>
internal static class BraintreeTransactionStatusMapper
{
    /// <summary>
    /// Maps a transaction. An answer that is not for the payment that was asked about is never believed, whatever it
    /// says: it is pending, which credits and declines nothing. A transaction is paid only when it carries the
    /// payment's reference as its order id, an id, a currency this plugin knows and an amount that reads exactly and is
    /// above zero. Otherwise it is pending, so a half readable answer never pays an invoice.
    /// </summary>
    /// <param name="transaction">The transaction as Braintree reports it.</param>
    /// <param name="reference">The reference of the payment the host asked about.</param>
    /// <param name="logger">Logger for the warning written when an answer does not check out.</param>
    /// <returns>
    /// The mapped status, with the transaction id and the amount when paid, and the documented word of the status
    /// (<c>unknown</c> for one the plugin does not know) as the gateway status text.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">The status of the transaction is not a defined status.</exception>
    public static GatewayPaymentStatus Map(BraintreeTransaction transaction, string reference, ILogger logger)
    {
        var word = BraintreeWire.WordOf(transaction.Status);
        if (!transaction.IsFor(reference))
        {
            return Unusable(word, logger);
        }

        return BraintreeTransactionStatuses.VerdictOf(transaction.Status) switch
        {
            BraintreeVerdict.Paid => MapPaid(transaction, word, logger),
            BraintreeVerdict.Declined => new GatewayPaymentStatus(GatewayPaymentState.Declined, null, word),
            BraintreeVerdict.Pending => new GatewayPaymentStatus(GatewayPaymentState.Pending, null, word),
            _ => throw new ArgumentOutOfRangeException(nameof(transaction), "Unknown Braintree verdict."),
        };
    }

    /// <summary>
    /// Maps a transaction Braintree reports as taken, failing closed when the answer does not check out.
    /// </summary>
    /// <param name="transaction">The transaction, already known to carry the reference.</param>
    /// <param name="word">The documented word of the status, which the host is given.</param>
    /// <param name="logger">Logger for the warning.</param>
    /// <returns>Paid when the id, the currency and the amount are good, otherwise pending.</returns>
    private static GatewayPaymentStatus MapPaid(BraintreeTransaction transaction, string word, ILogger logger)
    {
        var currency = BraintreeCurrencies.FromAlpha(transaction.CurrencyCode);
        if (string.IsNullOrEmpty(transaction.Id) || currency is null || transaction.AmountMinor is not > 0)
        {
            return Unusable(word, logger);
        }

        return new GatewayPaymentStatus(
            GatewayPaymentState.Paid, transaction.Id, word, transaction.AmountMinor, currency.Numeric);
    }

    /// <summary>
    /// Keeps an answer that does not check out pending, and writes the warning.
    /// </summary>
    /// <param name="word">The documented word of the status, which the host is given.</param>
    /// <param name="logger">Logger for the warning.</param>
    /// <returns>A pending status that carries no transaction id and no amount.</returns>
    private static GatewayPaymentStatus Unusable(string word, ILogger logger)
    {
        logger.LogWarning(
            "A Braintree transaction reports a final state but its order, id, currency or amount does not check out, "
            + "so it is reported as pending");
        return new GatewayPaymentStatus(GatewayPaymentState.Pending, null, word);
    }
}
