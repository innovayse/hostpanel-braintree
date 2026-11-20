namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure;

/// <summary>
/// The texts of the checkout page in one language.
/// </summary>
/// <param name="Language">The language code of the texts, for example <c>en</c>.</param>
/// <param name="Title">The title of the page.</param>
/// <param name="Pay">The text of the pay button.</param>
/// <param name="Failure">The message shown when the card form cannot be loaded.</param>
internal sealed record BraintreeCheckoutText(string Language, string Title, string Pay, string Failure);
