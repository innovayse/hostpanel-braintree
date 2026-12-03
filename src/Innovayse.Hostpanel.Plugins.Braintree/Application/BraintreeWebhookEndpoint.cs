using System.Text;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Host;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Braintree.Application;

/// <summary>
/// The webhook route Braintree posts notifications to. The <c>bt_signature</c> is verified over the <c>bt_payload</c>
/// with the configured keys before the payload is decoded. A verified notification about a payment of this plugin only
/// asks the host to read that payment again, through <see cref="IPluginHostPaymentApi"/>; the host then calls
/// <see cref="BraintreePaymentGateway.GetStatusAsync(string, CancellationToken)"/>, which reads Braintree. The route
/// never marks a payment paid, so a repeated or replayed notification only causes another read.
/// </summary>
internal sealed class BraintreeWebhookEndpoint
{
    /// <summary>
    /// The status of a handled notification.
    /// </summary>
    private const int OkStatus = 200;

    /// <summary>
    /// The status of a body that is not a readable notification.
    /// </summary>
    private const int BadRequestStatus = 400;

    /// <summary>
    /// The status of a notification whose signature does not verify.
    /// </summary>
    private const int ForbiddenStatus = 403;

    /// <summary>
    /// The status of a request to a route the endpoint does not serve.
    /// </summary>
    private const int NotFoundStatus = 404;

    /// <summary>
    /// The status of a body that is not a form.
    /// </summary>
    private const int UnsupportedMediaTypeStatus = 415;

    /// <summary>
    /// The error code of a request to a route the endpoint does not serve.
    /// </summary>
    private const string NotFoundCode = "not_found";

    /// <summary>
    /// The error code of a body that is not a form.
    /// </summary>
    private const string UnsupportedMediaTypeCode = "unsupported_media_type";

    /// <summary>
    /// The error code of a form without the signature and the payload.
    /// </summary>
    private const string InvalidBodyCode = "invalid_body";

    /// <summary>
    /// The error code of a signature that does not verify.
    /// </summary>
    private const string InvalidSignatureCode = "invalid_signature";

    /// <summary>
    /// The error code of a verified payload that is not a readable notification.
    /// </summary>
    private const string InvalidPayloadCode = "invalid_payload";

    /// <summary>
    /// The form field of the signature.
    /// </summary>
    private const string SignatureField = "bt_signature";

    /// <summary>
    /// The form field of the payload.
    /// </summary>
    private const string PayloadField = "bt_payload";

    /// <summary>
    /// The media type of the answer to a handled notification.
    /// </summary>
    private const string PlainTextContentType = "text/plain; charset=utf-8";

    /// <summary>
    /// The body of the answer to a handled notification.
    /// </summary>
    private static readonly byte[] AcceptedBody = Encoding.UTF8.GetBytes("OK");

    /// <summary>
    /// Verifies the signature of a notification.
    /// </summary>
    private readonly BraintreeWebhookSignature _signature;

    /// <summary>
    /// Structured logger; it never receives a key, a signature or a payload.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes the endpoint.
    /// </summary>
    /// <param name="signature">Verifies the signature of a notification with the configured keys.</param>
    /// <param name="logger">Structured logger.</param>
    public BraintreeWebhookEndpoint(BraintreeWebhookSignature signature, ILogger logger)
    {
        _signature = signature;
        _logger = logger;
    }

    /// <summary>
    /// Answers one request to the webhook route.
    /// </summary>
    /// <param name="call">The request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A plain text acknowledgement, or a problem.</returns>
    public async Task<PluginReply> HandleAsync(PluginCall call, CancellationToken ct)
    {
        if (call.Area != PluginArea.Callback
            || call.Method != PluginRouteMethod.Post
            || call.Route != BraintreeRoutes.WebhookRoute)
        {
            return PluginReply.Problem(NotFoundStatus, NotFoundCode);
        }

        if (!BraintreeFormBody.IsForm(call.ContentType))
        {
            return PluginReply.Problem(UnsupportedMediaTypeStatus, UnsupportedMediaTypeCode);
        }

        var fields = BraintreeFormBody.Parse(call.Body);
        if (fields is null
            || !fields.TryGetValue(SignatureField, out var signature)
            || !fields.TryGetValue(PayloadField, out var payload))
        {
            return PluginReply.Problem(BadRequestStatus, InvalidBodyCode);
        }

        // The signature is checked before the payload is decoded or parsed.
        if (!_signature.IsValid(signature, payload))
        {
            _logger.LogWarning("A Braintree webhook with a signature that does not verify was refused");
            return PluginReply.Problem(ForbiddenStatus, InvalidSignatureCode);
        }

        var notification = BraintreeWebhookPayload.Parse(payload);
        if (notification is null)
        {
            return PluginReply.Problem(BadRequestStatus, InvalidPayloadCode);
        }

        // A notification is a hint, never proof. Only a reference this plugin made is passed on, so a notification about
        // another integration's transaction on the same account asks for nothing.
        if (notification.OrderId is { } reference
            && BraintreeOrderReferences.IsValid(reference)
            && call.Host is IPluginHostPaymentApi payments)
        {
            await payments.RequestOrderReadAsync(reference, ct);
        }
        else
        {
            _logger.LogInformation(
                "A Braintree webhook of kind {Kind} names no payment of this plugin", notification.Kind);
        }

        return PluginReply.Raw(OkStatus, AcceptedBody, PlainTextContentType);
    }
}
