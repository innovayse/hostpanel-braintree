using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure;

/// <summary>
/// The one place the wire shapes become the plugin's own values. A wire member that is missing stays missing here, and
/// the code that acts on a value decides what a missing one means.
/// </summary>
internal static class BraintreeWireMapper
{
    /// <summary>
    /// Reads a transaction.
    /// </summary>
    /// <param name="wire">The transaction as Braintree wrote it.</param>
    /// <returns>The transaction, with its status read by exact word and its amounts read exactly.</returns>
    public static BraintreeTransaction ToDomain(BraintreeTransactionWire wire)
    {
        return new BraintreeTransaction(
            wire.Id,
            wire.OrderId,
            BraintreeWire.ReadTransactionStatus(wire.Status),
            wire.Amount?.CurrencyIsoCode,
            ReadMinor(wire.Amount),
            (wire.Refunds ?? []).OfType<BraintreeRefundWire>().Select(refund => ToDomain(refund)).ToList());
    }

    /// <summary>
    /// Reads a refund.
    /// </summary>
    /// <param name="wire">The refund as Braintree wrote it.</param>
    /// <returns>The refund.</returns>
    public static BraintreeRefund ToDomain(BraintreeRefundWire wire)
    {
        return new BraintreeRefund(wire.Id, wire.OrderId, ReadMinor(wire.Amount));
    }

    /// <summary>
    /// Reads an amount in minor units.
    /// </summary>
    /// <param name="amount">The amount as Braintree wrote it; may be <see langword="null"/>.</param>
    /// <returns>
    /// The minor units, or <see langword="null"/> when the amount is missing, in a currency the plugin does not know,
    /// or not an exact number of that currency.
    /// </returns>
    private static long? ReadMinor(BraintreeAmountWire? amount)
    {
        var currency = BraintreeCurrencies.FromAlpha(amount?.CurrencyIsoCode);
        return currency is null ? null : BraintreeAmounts.TryParseMinor(amount?.Value, currency);
    }
}
