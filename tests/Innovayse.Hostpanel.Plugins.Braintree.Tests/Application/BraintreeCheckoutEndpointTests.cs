using System.Net;
using System.Text;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Application;

/// <summary>
/// The checkout page route: it opens only for a payment the plugin is keeping, and it moves no money.
/// </summary>
public sealed class BraintreeCheckoutEndpointTests
{
    /// <summary>
    /// Builds the call the host makes for a request to the checkout route.
    /// </summary>
    /// <param name="order">The value of the <c>order</c> query parameter, or <see langword="null"/> for none.</param>
    /// <param name="area">The area of the call.</param>
    /// <param name="method">The method of the call.</param>
    /// <param name="route">The route of the call.</param>
    /// <param name="language">The language of the call.</param>
    /// <returns>The call.</returns>
    private static PluginCall CallFor(
        string? order,
        PluginArea area = PluginArea.Callback,
        PluginRouteMethod method = PluginRouteMethod.Get,
        string route = BraintreeRoutes.CheckoutRoute,
        string language = "en")
    {
        var query = new Dictionary<string, IReadOnlyList<string>>();
        if (order is not null)
        {
            query[BraintreeRoutes.OrderParameter] = [order];
        }

        return new PluginCall
        {
            Area = area,
            Method = method,
            Route = route,
            Language = language,
            Caller = new PluginCaller { UserRef = "anonymous" },
            Host = new FakePluginHost(),
            Store = new InMemoryPluginStore(),
            Query = query,
        };
    }

    /// <summary>
    /// A payment the plugin keeps gets the page, with a client token made for the visit.
    /// </summary>
    [Fact]
    public async Task Handle_KeptPayment_AnswersThePageWithAFreshClientToken()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(
            BraintreeSamples.CreateClientToken, HttpStatusCode.OK, BraintreeSamples.ClientToken("tok-123"));

        var reply = await harness.Gateway.HandleAsync(CallFor(reference), CancellationToken.None);

        Assert.Equal(PluginReplyKind.Raw, reply.Kind);
        Assert.Equal(200, reply.Status);
        Assert.Equal("text/html; charset=utf-8", reply.ContentType);
        var page = Encoding.UTF8.GetString(reply.RawBody.Span);
        Assert.Contains("data-token=\"tok-123\"", page, StringComparison.Ordinal);
        Assert.Contains(
            "data-return=\"" + WebUtility.HtmlEncode(GatewayHarness.ReturnUrl) + "\"", page, StringComparison.Ordinal);
        Assert.Contains(BraintreeCheckoutPage.DropInScriptUrl, page, StringComparison.Ordinal);
        Assert.Equal(1, harness.Handler.Count(BraintreeSamples.CreateClientToken));
        Assert.Equal(0, harness.Handler.Count(BraintreeSamples.ChargePaymentMethod));
    }

    /// <summary>
    /// A reference that is malformed, unknown or expired gets the same 404, so the route tells nobody which exist.
    /// </summary>
    /// <param name="kind">Which kind of bad reference to send.</param>
    [Theory]
    [InlineData("none")]
    [InlineData("malformed")]
    [InlineData("unknown")]
    [InlineData("expired")]
    public async Task Handle_NoPaymentToPay_AnswersTheSame404(string kind)
    {
        var harness = new GatewayHarness();
        var kept = (await harness.CreatePaymentAsync()).GatewayOrderId;
        var order = kind switch
        {
            "none" => null,
            "malformed" => "INV-1001",
            "unknown" => "INV-1001.AbCdEfGhIjKlMnOpQrSt-_",
            _ => kept,
        };
        if (kind == "expired")
        {
            await harness.Store.AdvanceAsync(TimeSpan.FromHours(25));
        }

        var reply = await harness.Gateway.HandleAsync(CallFor(order), CancellationToken.None);

        Assert.Equal(PluginReplyKind.Problem, reply.Kind);
        Assert.Equal(404, reply.Status);
        Assert.Equal("order_not_found", reply.Code);
        Assert.Empty(harness.Handler.Requests);
    }

    /// <summary>
    /// Only a GET of the checkout route as a callback is answered.
    /// </summary>
    /// <param name="area">The area.</param>
    /// <param name="method">The method.</param>
    /// <param name="route">The route.</param>
    [Theory]
    [InlineData(PluginArea.Client, PluginRouteMethod.Get, "/checkout")]
    [InlineData(PluginArea.Callback, PluginRouteMethod.Post, "/checkout")]
    [InlineData(PluginArea.Callback, PluginRouteMethod.Get, "/webhook")]
    public async Task Handle_AnythingButTheCheckoutGet_Is404(PluginArea area, PluginRouteMethod method, string route)
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;

        var reply = await harness.Gateway.HandleAsync(CallFor(reference, area, method, route), CancellationToken.None);

        Assert.Equal(404, reply.Status);
        Assert.Empty(harness.Handler.Requests);
    }

    /// <summary>
    /// A client token that carries markup is encoded, so it cannot break out of its attribute.
    /// </summary>
    [Fact]
    public async Task Handle_ClientTokenWithMarkup_IsEncodedInThePage()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(
            BraintreeSamples.CreateClientToken,
            HttpStatusCode.OK,
            BraintreeSamples.ClientToken("\"><script>x()</script>"));

        var reply = await harness.Gateway.HandleAsync(CallFor(reference), CancellationToken.None);

        var page = Encoding.UTF8.GetString(reply.RawBody.Span);
        Assert.DoesNotContain("<script>x()", page, StringComparison.Ordinal);
        Assert.Contains("&quot;&gt;&lt;script&gt;x()", page, StringComparison.Ordinal);
    }
}
