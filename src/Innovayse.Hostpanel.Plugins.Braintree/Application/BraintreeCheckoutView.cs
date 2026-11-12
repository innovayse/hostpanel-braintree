namespace Innovayse.Hostpanel.Plugins.Braintree.Application;

/// <summary>
/// What the checkout page needs.
/// </summary>
/// <param name="ClientToken">The client token that mounts Drop-in; it is meant to reach the browser.</param>
/// <param name="ReturnUrl">The absolute address of the host the payer is sent back to with the nonce.</param>
/// <param name="Language">The language of the host call, for example <c>en</c>, <c>ru</c> or <c>hy</c>.</param>
internal sealed record BraintreeCheckoutView(string ClientToken, string ReturnUrl, string Language);
