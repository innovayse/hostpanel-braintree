namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// One sale the plugin asks Braintree to make: a payment method nonce charged for an amount, with what the plugin kept
/// about the payment.
/// </summary>
/// <param name="Nonce">The payment method nonce Drop-in produced.</param>
/// <param name="Reference">The reference of the payment, kept on the transaction as its order id.</param>
/// <param name="AmountMinor">The amount to charge, in minor units.</param>
/// <param name="Currency">The currency of the amount.</param>
/// <param name="DeviceData">The device data for the fraud tools, or <see langword="null"/> for none.</param>
/// <param name="Customer">What is known about the payer, or <see langword="null"/> for nothing.</param>
/// <param name="Lines">The lines of the invoice, or <see langword="null"/> for none.</param>
internal sealed record BraintreeCharge(
    string Nonce,
    string Reference,
    long AmountMinor,
    BraintreeCurrency Currency,
    string? DeviceData,
    BraintreeCustomerDetails? Customer,
    IReadOnlyList<BraintreeLineItem>? Lines);
