namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// The callback routes of the plugin: the checkout page, where the payer completes the card step, and the webhook.
/// </summary>
internal static class BraintreeRoutes
{
    /// <summary>
    /// The path of the checkout route below the callback base, as <c>plugin.json</c> declares it.
    /// </summary>
    public const string CheckoutRoute = "/checkout";

    /// <summary>
    /// The path of the webhook route below the callback base, as <c>plugin.json</c> declares it.
    /// </summary>
    public const string WebhookRoute = "/webhook";

    /// <summary>
    /// The query parameter that carries the reference of the payment.
    /// </summary>
    public const string OrderParameter = "order";

    /// <summary>
    /// The path under which the host serves the callback routes of this plugin.
    /// </summary>
    private const string CallbackBase = "/api/plugins/braintree/callback";

    /// <summary>
    /// Builds the address of the checkout page of a payment. The host is the one the payer is returned to, so the page
    /// is served from the same origin.
    /// </summary>
    /// <param name="returnUrl">The absolute return address the host gave for the payment.</param>
    /// <param name="reference">The reference of the payment.</param>
    /// <returns>The absolute address of the checkout page.</returns>
    public static string CheckoutUrl(Uri returnUrl, string reference)
    {
        return returnUrl.GetLeftPart(UriPartial.Authority)
            + CallbackBase
            + CheckoutRoute
            + "?"
            + OrderParameter
            + "="
            + Uri.EscapeDataString(reference);
    }
}
