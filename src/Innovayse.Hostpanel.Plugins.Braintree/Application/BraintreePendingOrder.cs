using Innovayse.Hostpanel.Plugins.Braintree.Domain;

namespace Innovayse.Hostpanel.Plugins.Braintree.Application;

/// <summary>
/// A payment that was created and has not been charged yet. The charge needs the amount, and the return address is
/// where the checkout page sends the payer on, so both are kept at the host's word and the payer never supplies them.
/// What is known about the payer and the invoice is kept too, because the charge has no payment instruction of its own.
/// An entry written before these two existed reads them as none.
/// </summary>
/// <param name="AmountMinor">The amount to charge, in minor units.</param>
/// <param name="Currency">The alphabetic currency code the amount is in.</param>
/// <param name="ReturnUrl">The absolute https address of the host the payer comes back to.</param>
/// <param name="Customer">The cleaned details of the payer, or <see langword="null"/> for none.</param>
/// <param name="Lines">The checked lines of the invoice, or <see langword="null"/> for none.</param>
internal sealed record BraintreePendingOrder(
    long AmountMinor,
    string Currency,
    string ReturnUrl,
    BraintreeCustomerDetails? Customer = null,
    IReadOnlyList<BraintreeLineItem>? Lines = null);
