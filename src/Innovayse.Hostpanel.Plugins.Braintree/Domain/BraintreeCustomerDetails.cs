namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// What the plugin tells Braintree about the payer, so the fraud tools have something to check. Every member is
/// optional and already cleaned: a value Braintree could refuse is left out, because a charge must never fail over
/// information that only helps.
/// </summary>
/// <param name="FirstName">The first name, or <see langword="null"/> for none.</param>
/// <param name="LastName">The last name, or <see langword="null"/> for none.</param>
/// <param name="Email">The e-mail address, or <see langword="null"/> for none.</param>
/// <param name="PhoneNumber">The phone number, or <see langword="null"/> for none.</param>
internal sealed record BraintreeCustomerDetails(
    string? FirstName, string? LastName, string? Email, string? PhoneNumber);
