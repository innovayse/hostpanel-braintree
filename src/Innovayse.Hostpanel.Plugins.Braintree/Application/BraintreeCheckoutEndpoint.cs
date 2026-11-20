using System.Net.Mime;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;

namespace Innovayse.Hostpanel.Plugins.Braintree.Application;

/// <summary>
/// The checkout page of a payment, served as a public callback route. The payer opens it from the browser step the
/// plugin returned; it mounts Drop-in with a client token made for this visit and sends the payer back to the host
/// with the payment method nonce. The route moves no money and decides nothing: a payment is charged by
/// <see cref="BraintreePaymentGateway.CompleteAsync"/> and settled by reading its status.
/// </summary>
internal sealed class BraintreeCheckoutEndpoint
{
    /// <summary>
    /// The status of a reply for a payer who has no payment to pay.
    /// </summary>
    private const int NotFoundStatus = 404;

    /// <summary>
    /// The error code of that reply. The same code answers a reference that is malformed, unknown, expired or already
    /// charged, so the route tells nobody which references exist.
    /// </summary>
    private const string OrderNotFoundCode = "order_not_found";

    /// <summary>
    /// The media type of the page.
    /// </summary>
    private const string HtmlContentType = MediaTypeNames.Text.Html + "; charset=utf-8";

    /// <summary>
    /// Makes the client token.
    /// </summary>
    private readonly IBraintreeApi _api;

    /// <summary>
    /// Holds the payments that wait for their payer.
    /// </summary>
    private readonly BraintreePendingOrderStore _orders;

    /// <summary>
    /// Renders the page.
    /// </summary>
    private readonly IBraintreeCheckoutPage _page;

    /// <summary>
    /// What the administrator turned on for the page.
    /// </summary>
    private readonly BraintreeCheckoutFeatures _features;

    /// <summary>
    /// Initializes the endpoint.
    /// </summary>
    /// <param name="api">The Braintree port, used to make the client token.</param>
    /// <param name="orders">The payments that wait for their payer.</param>
    /// <param name="page">Renders the page.</param>
    /// <param name="features">What the administrator turned on for the page.</param>
    public BraintreeCheckoutEndpoint(
        IBraintreeApi api,
        BraintreePendingOrderStore orders,
        IBraintreeCheckoutPage page,
        BraintreeCheckoutFeatures features)
    {
        _api = api;
        _orders = orders;
        _page = page;
        _features = features;
    }

    /// <summary>
    /// Answers one request to the checkout route.
    /// </summary>
    /// <param name="call">The request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The page, or a not found problem.</returns>
    public async Task<PluginReply> HandleAsync(PluginCall call, CancellationToken ct)
    {
        if (call.Area != PluginArea.Callback
            || call.Method != PluginRouteMethod.Get
            || call.Route != BraintreeRoutes.CheckoutRoute)
        {
            return PluginReply.Problem(NotFoundStatus, OrderNotFoundCode);
        }

        // Only the first value counts, as for every other route of the host.
        var reference = call.Query.TryGetValue(BraintreeRoutes.OrderParameter, out var values)
            ? values.FirstOrDefault()
            : null;
        if (!BraintreeOrderReferences.IsValid(reference))
        {
            return PluginReply.Problem(NotFoundStatus, OrderNotFoundCode);
        }

        var order = await _orders.FindAsync(reference, ct);
        if (order is null)
        {
            return PluginReply.Problem(NotFoundStatus, OrderNotFoundCode);
        }

        // The currency was checked when the payment was created, so a kept one that no longer reads is a lost payment.
        var currency = BraintreeCurrencies.FromAlpha(order.Currency);
        if (currency is null)
        {
            return PluginReply.Problem(NotFoundStatus, OrderNotFoundCode);
        }

        var token = await _api.CreateClientTokenAsync(ct);
        var options = BraintreeDropInOptions.Build(_features, order.AmountMinor, currency, call.Language);
        var page = _page.Render(
            new BraintreeCheckoutView(token, order.ReturnUrl, call.Language, options, _features.GooglePay));
        return PluginReply.Raw(200, page, HtmlContentType);
    }
}
