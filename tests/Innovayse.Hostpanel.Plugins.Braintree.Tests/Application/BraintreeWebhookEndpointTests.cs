using System.Net;
using System.Text;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Host;
using Hostpanel.Sdk.Plugins.Payment;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Application;

/// <summary>
/// The webhook route: a notification is verified by its signature before it is read, and a verified one only asks the
/// host to read the payment again, so it never marks a payment paid and a repeat is harmless.
/// </summary>
public sealed class BraintreeWebhookEndpointTests
{
    /// <summary>
    /// Builds the call the host makes for a webhook post.
    /// </summary>
    /// <param name="body">The raw body.</param>
    /// <param name="host">The host facts the call carries.</param>
    /// <param name="contentType">The media type of the body.</param>
    /// <param name="method">The method of the call.</param>
    /// <returns>The call.</returns>
    private static PluginCall WebhookCall(
        byte[] body,
        IPluginHostApi host,
        string? contentType = BraintreeFormBody.MediaType,
        PluginRouteMethod method = PluginRouteMethod.Post)
    {
        return new PluginCall
        {
            Area = PluginArea.Callback,
            Method = method,
            Route = BraintreeRoutes.WebhookRoute,
            Language = "en",
            Caller = new PluginCaller { UserRef = "anonymous" },
            Host = host,
            Store = new InMemoryPluginStore(),
            Body = body,
            ContentType = contentType,
        };
    }

    /// <summary>
    /// Builds a signed form body for a transaction notification.
    /// </summary>
    /// <param name="kind">The notification kind.</param>
    /// <param name="orderId">The order id of the transaction.</param>
    /// <returns>The body.</returns>
    private static byte[] SignedBody(string kind, string? orderId)
    {
        var payload = BraintreeWebhooks.Payload(kind, orderId);
        return BraintreeWebhooks.FormBody(BraintreeWebhooks.Sign(payload), payload);
    }

    /// <summary>
    /// A verified settled notification for a payment of this plugin asks the host to read that payment, answers 200 with
    /// plain text, and calls nothing at Braintree.
    /// </summary>
    [Fact]
    public async Task Handle_VerifiedNotificationForOurPayment_AsksTheHostToReadIt()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        var host = new RecordingPaymentHost();

        var reply = await harness.Gateway.HandleAsync(
            WebhookCall(SignedBody("transaction_settled", reference), host), CancellationToken.None);

        Assert.Equal(PluginReplyKind.Raw, reply.Kind);
        Assert.Equal(200, reply.Status);
        Assert.Equal(reference, Assert.Single(host.ReadRequests));
        Assert.Empty(harness.Handler.Requests);
    }

    /// <summary>
    /// A notification for a declined settlement is handled the same way: the host reads the payment and records what
    /// Braintree answers there.
    /// </summary>
    [Fact]
    public async Task Handle_VerifiedSettlementDeclined_AsksTheHostToReadIt()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        var host = new RecordingPaymentHost();

        var reply = await harness.Gateway.HandleAsync(
            WebhookCall(SignedBody("transaction_settlement_declined", reference), host), CancellationToken.None);

        Assert.Equal(200, reply.Status);
        Assert.Equal(reference, Assert.Single(host.ReadRequests));
    }

    /// <summary>
    /// A repeated notification only asks for another read: the route never reports a payment as paid itself, so it
    /// cannot mark an invoice paid twice.
    /// </summary>
    [Fact]
    public async Task Handle_RepeatedNotification_OnlyAsksForAnotherRead()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        var host = new RecordingPaymentHost();
        var body = SignedBody("transaction_settled", reference);

        var first = await harness.Gateway.HandleAsync(WebhookCall(body, host), CancellationToken.None);
        var second = await harness.Gateway.HandleAsync(WebhookCall(body, host), CancellationToken.None);

        Assert.Equal(200, first.Status);
        Assert.Equal(200, second.Status);
        Assert.Equal(new[] { reference, reference }, host.ReadRequests);
        Assert.Empty(harness.Handler.Requests);
    }

    /// <summary>
    /// A signature that does not match the payload is refused with 403 before the payload is read, and nothing is asked
    /// of the host.
    /// </summary>
    [Fact]
    public async Task Handle_WrongSignature_IsRefusedAndAsksNothing()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        var host = new RecordingPaymentHost();
        var payload = BraintreeWebhooks.Payload("transaction_settled", reference);
        var forged = BraintreeWebhooks.Sign(payload, GatewayHarness.PublicKey, "another-private-key");

        var reply = await harness.Gateway.HandleAsync(
            WebhookCall(BraintreeWebhooks.FormBody(forged, payload), host), CancellationToken.None);

        Assert.Equal(PluginReplyKind.Problem, reply.Kind);
        Assert.Equal(403, reply.Status);
        Assert.Empty(host.ReadRequests);
    }

    /// <summary>
    /// A payload changed after it was signed is refused, so a valid signature cannot be reused for another payment.
    /// </summary>
    [Fact]
    public async Task Handle_PayloadSwappedUnderAValidSignature_IsRefused()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        var host = new RecordingPaymentHost();
        var signed = BraintreeWebhooks.Payload("transaction_settled", "INV-9.otherpaymentsuffix0001");
        var swapped = BraintreeWebhooks.Payload("transaction_settled", reference);

        var reply = await harness.Gateway.HandleAsync(
            WebhookCall(BraintreeWebhooks.FormBody(BraintreeWebhooks.Sign(signed), swapped), host),
            CancellationToken.None);

        Assert.Equal(403, reply.Status);
        Assert.Empty(host.ReadRequests);
    }

    /// <summary>
    /// A signature made for another public key is refused.
    /// </summary>
    [Fact]
    public async Task Handle_SignatureOfAnotherPublicKey_IsRefused()
    {
        var harness = new GatewayHarness();
        var host = new RecordingPaymentHost();
        var payload = BraintreeWebhooks.Payload("transaction_settled", "INV-1001.x");
        var signature = BraintreeWebhooks.Sign(payload, "pubkey-other", GatewayHarness.PrivateKey);

        var reply = await harness.Gateway.HandleAsync(
            WebhookCall(BraintreeWebhooks.FormBody(signature, payload), host), CancellationToken.None);

        Assert.Equal(403, reply.Status);
        Assert.Empty(host.ReadRequests);
    }

    /// <summary>
    /// A verified notification whose order id is not a reference this plugin made, such as a transaction of another
    /// integration on the same account, is acknowledged but asks the host for nothing.
    /// </summary>
    [Theory]
    [InlineData("not a reference")]
    [InlineData(null)]
    public async Task Handle_VerifiedNotificationWithForeignReference_AsksNothing(string? orderId)
    {
        var harness = new GatewayHarness();
        var host = new RecordingPaymentHost();

        var reply = await harness.Gateway.HandleAsync(
            WebhookCall(SignedBody("transaction_settled", orderId), host), CancellationToken.None);

        Assert.Equal(200, reply.Status);
        Assert.Empty(host.ReadRequests);
    }

    /// <summary>
    /// A host without the payment read request is still answered 200: the host reads pending payments on its own
    /// schedule.
    /// </summary>
    [Fact]
    public async Task Handle_HostWithoutPaymentApi_IsAcknowledged()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;

        var reply = await harness.Gateway.HandleAsync(
            WebhookCall(SignedBody("transaction_settled", reference), new FakePluginHost()), CancellationToken.None);

        Assert.Equal(200, reply.Status);
    }

    /// <summary>
    /// A body that is not a form, a form without both fields, and a verified payload that is not a notification are
    /// refused without asking the host.
    /// </summary>
    [Fact]
    public async Task Handle_UnreadableBodies_AreRefused()
    {
        var harness = new GatewayHarness();
        var host = new RecordingPaymentHost();
        var notXml = BraintreeWebhooks.RawPayload("<other/>");

        var json = await harness.Gateway.HandleAsync(
            WebhookCall(Encoding.UTF8.GetBytes("{}"), host, "application/json"), CancellationToken.None);
        var missing = await harness.Gateway.HandleAsync(
            WebhookCall(Encoding.UTF8.GetBytes("bt_signature=x"), host), CancellationToken.None);
        var foreign = await harness.Gateway.HandleAsync(
            WebhookCall(BraintreeWebhooks.FormBody(BraintreeWebhooks.Sign(notXml), notXml), host),
            CancellationToken.None);

        Assert.Equal(415, json.Status);
        Assert.Equal(400, missing.Status);
        Assert.Equal(400, foreign.Status);
        Assert.Empty(host.ReadRequests);
    }

    /// <summary>
    /// Only a post is a webhook: a get of the route is not found.
    /// </summary>
    [Fact]
    public async Task Handle_GetOfTheWebhookRoute_IsNotFound()
    {
        var harness = new GatewayHarness();
        var host = new RecordingPaymentHost();

        var reply = await harness.Gateway.HandleAsync(
            WebhookCall([], host, null, PluginRouteMethod.Get), CancellationToken.None);

        Assert.Equal(404, reply.Status);
        Assert.Empty(host.ReadRequests);
    }

    /// <summary>
    /// A refused webhook writes no key, signature or payload to the log or the reply.
    /// </summary>
    [Fact]
    public async Task Handle_RefusedWebhook_LeaksNoSecret()
    {
        var harness = new GatewayHarness();
        var host = new RecordingPaymentHost();
        var payload = BraintreeWebhooks.Payload("transaction_settled", "INV-1001.x");
        var forged = BraintreeWebhooks.Sign(payload, GatewayHarness.PublicKey, "another-private-key");

        var reply = await harness.Gateway.HandleAsync(
            WebhookCall(BraintreeWebhooks.FormBody(forged, payload), host), CancellationToken.None);

        var logged = string.Join("\n", harness.Logger.Entries.Select(entry => entry.Message));
        var answered = (reply.Detail ?? string.Empty) + reply.Code;
        foreach (var secret in new[] { GatewayHarness.PrivateKey, GatewayHarness.PublicKey, forged, payload.Trim() })
        {
            Assert.DoesNotContain(secret, logged, StringComparison.Ordinal);
            Assert.DoesNotContain(secret, answered, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// A webhook never changes what the status read answers: the payment is pending until Braintree has a transaction.
    /// </summary>
    [Fact]
    public async Task Handle_VerifiedNotification_DoesNotMakeThePaymentPaid()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());

        await harness.Gateway.HandleAsync(
            WebhookCall(SignedBody("transaction_settled", reference), new RecordingPaymentHost()),
            CancellationToken.None);
        var status = await harness.Gateway.GetStatusAsync(reference, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Pending, status.State);
    }
}
