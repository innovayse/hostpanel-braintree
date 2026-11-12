namespace Innovayse.Hostpanel.Plugins.Braintree.Application;

/// <summary>
/// A payment that was created and has not been charged yet. The charge needs the amount, and the return address is
/// where the checkout page sends the payer on, so both are kept at the host's word and the payer never supplies them.
/// </summary>
/// <param name="AmountMinor">The amount to charge, in minor units.</param>
/// <param name="Currency">The alphabetic currency code the amount is in.</param>
/// <param name="ReturnUrl">The absolute https address of the host the payer comes back to.</param>
internal sealed record BraintreePendingOrder(long AmountMinor, string Currency, string ReturnUrl);
