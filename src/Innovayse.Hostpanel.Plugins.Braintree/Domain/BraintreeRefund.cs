namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// A refund of a Braintree transaction, already read from the wire.
/// </summary>
/// <param name="Id">The Braintree id of the refund; may be <see langword="null"/> in a faulty answer.</param>
/// <param name="OrderId">
/// The order id the refund carries; the plugin sets it to the host's refund id, which is how a repeated refund is
/// recognised.
/// </param>
/// <param name="AmountMinor">
/// The amount in minor units, or <see langword="null"/> when it does not read exactly in a currency the plugin knows.
/// </param>
internal sealed record BraintreeRefund(string? Id, string? OrderId, long? AmountMinor);
