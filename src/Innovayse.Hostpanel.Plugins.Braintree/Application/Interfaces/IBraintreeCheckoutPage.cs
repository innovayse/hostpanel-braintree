namespace Innovayse.Hostpanel.Plugins.Braintree.Application.Interfaces;

/// <summary>
/// Renders the checkout page where the payer completes the card step.
/// </summary>
internal interface IBraintreeCheckoutPage
{
    /// <summary>
    /// Renders the page.
    /// </summary>
    /// <param name="view">What the page shows and where it sends the payer on.</param>
    /// <returns>The page as UTF-8 bytes of HTML.</returns>
    byte[] Render(BraintreeCheckoutView view);
}
