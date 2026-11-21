using System.Net;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Innovayse.Hostpanel.Plugins.Braintree.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure;

/// <summary>
/// Low-level client for the Braintree GraphQL calls this plugin uses. It turns every failure into a
/// <see cref="BraintreeApiException"/> and never logs or reports a key, a nonce or a response body. The request goes
/// through <see cref="PluginHttp"/>, so it has a deadline, a refused connection has no inner exception, an answer from
/// another host is refused, and the body is read only up to <see cref="MaxResponseBytes"/>.
/// </summary>
internal sealed class BraintreeApiClient : IBraintreeApi
{
    /// <summary>
    /// The most bytes of an answer the client reads; the answers it expects are a few kilobytes at most.
    /// </summary>
    public const int MaxResponseBytes = 256 * 1024;

    /// <summary>
    /// The version of the GraphQL API the plugin is written against, sent in the <c>Braintree-Version</c> header.
    /// </summary>
    private const string ApiVersion = "2019-01-01";

    /// <summary>
    /// The header that carries the API version.
    /// </summary>
    private const string VersionHeader = "Braintree-Version";

    /// <summary>
    /// What the ping query answers when the keys and the environment work.
    /// </summary>
    private const string PingAnswer = "pong";

    /// <summary>
    /// The longest one call may take, for the answer to arrive and again for its body to be read.
    /// </summary>
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    /// HTTP client used for every call.
    /// </summary>
    private readonly HttpClient _http;

    /// <summary>
    /// The shared steps of a call to a gateway: the deadline, the bounded read and the check of the host.
    /// </summary>
    private readonly PluginHttp _gateway;

    /// <summary>
    /// The environment and keys every call is made with; the keys are never written to a log or an exception message.
    /// </summary>
    private readonly BraintreeClientOptions _options;

    /// <summary>
    /// The one endpoint every call goes to, and the only host an answer may come from.
    /// </summary>
    private readonly Uri _endpoint;

    /// <summary>
    /// The value of the authorization header, made once from the keys.
    /// </summary>
    private readonly AuthenticationHeaderValue _authorization;

    /// <summary>
    /// Structured logger; the keys and bodies are never logged.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes the client.
    /// </summary>
    /// <param name="http">HTTP client used for every call.</param>
    /// <param name="options">The environment and keys to call with.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="clock">The clock the deadline of every call runs on, so a test can drive it.</param>
    public BraintreeApiClient(HttpClient http, BraintreeClientOptions options, ILogger logger, TimeProvider clock)
    {
        _http = http;
        _gateway = new PluginHttp(clock);
        _options = options;
        _endpoint = BraintreeHosts.GraphQlEndpoint(options.Mode);
        _authorization = new AuthenticationHeaderValue(
            "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(options.PublicKey + ":" + options.PrivateKey)));
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<string> CreateClientTokenAsync(CancellationToken ct)
    {
        var data = await SendAsync(
            BraintreeOperation.CreateClientToken, BraintreeRequests.CreateClientToken(_options.MerchantAccountId), ct);
        return data.CreateClientToken?.ClientToken is { Length: > 0 } token
            ? token
            : throw new BraintreeApiException(
                BraintreeOperation.CreateClientToken, BraintreeFailureKind.ClientTokenNotUsable);
    }

    /// <inheritdoc/>
    public async Task<BraintreeTransaction> ChargeAsync(BraintreeCharge charge, CancellationToken ct)
    {
        var request = BraintreeRequests.ChargePaymentMethod(
            charge, _options.MerchantAccountId, _options.DescriptorName);
        var data = await SendAsync(BraintreeOperation.ChargePaymentMethod, request, ct);
        return data.ChargePaymentMethod?.Transaction is { } transaction
            ? BraintreeWireMapper.ToDomain(transaction)
            : throw new BraintreeApiException(
                BraintreeOperation.ChargePaymentMethod, BraintreeFailureKind.UnreadableAnswer);
    }

    /// <inheritdoc/>
    public async Task<BraintreeTransaction?> FindTransactionAsync(string reference, CancellationToken ct)
    {
        var data = await SendAsync(
            BraintreeOperation.FindTransaction, BraintreeRequests.FindTransaction(reference), ct);
        var edges = data.Search?.Transactions?.Edges
            ?? throw new BraintreeApiException(
                BraintreeOperation.FindTransaction, BraintreeFailureKind.UnreadableAnswer);
        return edges.Count switch
        {
            0 => null,
            1 => edges[0].Node is { } node
                ? BraintreeWireMapper.ToDomain(node)
                : throw new BraintreeApiException(
                    BraintreeOperation.FindTransaction, BraintreeFailureKind.UnreadableAnswer),
            _ => throw new BraintreeApiException(
                BraintreeOperation.FindTransaction, BraintreeFailureKind.AmbiguousTransactions),
        };
    }

    /// <inheritdoc/>
    public async Task<BraintreeTransaction?> GetTransactionAsync(string transactionId, CancellationToken ct)
    {
        var data = await SendAsync(
            BraintreeOperation.GetTransaction, BraintreeRequests.GetTransaction(transactionId), ct);
        if (data.Node is null)
        {
            return null;
        }

        // An id of another kind of object answers an object with no transaction fields, which is no transaction.
        return string.IsNullOrEmpty(data.Node.Id)
            ? throw new BraintreeApiException(
                BraintreeOperation.GetTransaction, BraintreeFailureKind.UnreadableAnswer)
            : BraintreeWireMapper.ToDomain(data.Node);
    }

    /// <inheritdoc/>
    public async Task<BraintreeRefund> RefundAsync(
        string transactionId, long amountMinor, BraintreeCurrency currency, string refundId, CancellationToken ct)
    {
        var request = BraintreeRequests.RefundTransaction(transactionId, amountMinor, currency, refundId);
        var data = await SendAsync(BraintreeOperation.RefundTransaction, request, ct);
        return data.RefundTransaction?.Refund is { } refund
            ? BraintreeWireMapper.ToDomain(refund)
            : throw new BraintreeApiException(
                BraintreeOperation.RefundTransaction, BraintreeFailureKind.RefundNotAccepted);
    }

    /// <inheritdoc/>
    public async Task<string> ReverseAsync(string transactionId, CancellationToken ct)
    {
        var data = await SendAsync(
            BraintreeOperation.ReverseTransaction, BraintreeRequests.ReverseTransaction(transactionId), ct);
        return data.ReverseTransaction?.Reversal?.Id is { Length: > 0 } id
            ? id
            : throw new BraintreeApiException(
                BraintreeOperation.ReverseTransaction, BraintreeFailureKind.ReversalNotAccepted);
    }

    /// <inheritdoc/>
    public async Task PingAsync(CancellationToken ct)
    {
        var data = await SendAsync(BraintreeOperation.Ping, BraintreeRequests.Ping(), ct);
        if (!string.Equals(data.Ping, PingAnswer, StringComparison.Ordinal))
        {
            throw new BraintreeApiException(BraintreeOperation.Ping, BraintreeFailureKind.UnreadableAnswer);
        }
    }

    /// <summary>
    /// Sends one operation and returns the data of a success answer.
    /// </summary>
    /// <param name="operation">What is being done, for the error message.</param>
    /// <param name="body">The request body.</param>
    /// <param name="ct">
    /// Cancellation token of the caller; a cancellation the caller asked for stays a cancellation.
    /// </param>
    /// <returns>The data of the answer.</returns>
    /// <exception cref="BraintreeApiException">
    /// Braintree answered with an error or a failure status, answered from another host, answered with too much or too
    /// slowly, answered something unreadable, or could not be reached in time.
    /// </exception>
    private async Task<BraintreeDataWire> SendAsync(
        BraintreeOperation operation, BraintreeGraphQlRequestWire body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, _endpoint)
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, MediaTypeNames.Application.Json),
        };
        request.Headers.Authorization = _authorization;
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(MediaTypeNames.Application.Json));
        request.Headers.TryAddWithoutValidation(VersionHeader, ApiVersion);

        try
        {
            using var response = await _gateway.SendAsync(_http, request, CallTimeout, ct);
            PluginHttp.EnsureFinalHost(response, _endpoint);
            var bytes = await _gateway.ReadBoundedAsync(response, MaxResponseBytes, CallTimeout, ct);
            return Read(operation, response.StatusCode, bytes);
        }
        catch (PluginHttpException ex)
        {
            // The helper's own message is fixed, but the cause is still named by its kind only.
            _logger.LogWarning("Braintree {Operation} did not complete: {Fault}", operation, ex.Fault);
            throw new BraintreeApiException(operation, FailureOf(ex.Fault));
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // The client gave up on its own: the caller did not cancel, so the call timed out.
            _logger.LogWarning("Braintree {Operation} timed out", operation);
            throw new BraintreeApiException(operation, BraintreeFailureKind.Timeout);
        }
    }

    /// <summary>
    /// Reads an answer: the data of a success, or the failure the answer names.
    /// </summary>
    /// <param name="operation">What was being done.</param>
    /// <param name="status">The HTTP status of the answer.</param>
    /// <param name="bytes">The body of the answer.</param>
    /// <returns>The data.</returns>
    /// <exception cref="BraintreeApiException">The answer is a failure, or carries no data.</exception>
    private BraintreeDataWire Read(BraintreeOperation operation, HttpStatusCode status, byte[] bytes)
    {
        var envelope = Deserialize(bytes);
        if (envelope?.Errors is { Count: > 0 } errors)
        {
            throw ErrorFailure(operation, status, errors[0]);
        }

        if ((int)status is < 200 or > 299)
        {
            _logger.LogWarning("Braintree {Operation} answered HTTP {Status}", operation, (int)status);
            throw new BraintreeApiException(operation, FailureOf(status), status);
        }

        return envelope?.Data
            ?? throw new BraintreeApiException(operation, BraintreeFailureKind.UnreadableAnswer, status);
    }

    /// <summary>
    /// Reads the body as an answer.
    /// </summary>
    /// <param name="bytes">The body.</param>
    /// <returns>The answer, or <see langword="null"/> when the body is not the JSON of an answer.</returns>
    private static BraintreeEnvelopeWire? Deserialize(byte[] bytes)
    {
        try
        {
            return JsonSerializer.Deserialize<BraintreeEnvelopeWire>(bytes);
        }
        catch (JsonException)
        {
            // The parser's message can quote the body, so it is not kept.
            return null;
        }
    }

    /// <summary>
    /// Builds the exception for an error entry, taking only its class and its code, and only as the tables allow.
    /// </summary>
    /// <param name="operation">What was being done.</param>
    /// <param name="status">The HTTP status of the answer.</param>
    /// <param name="error">The first error of the answer.</param>
    /// <returns>The exception.</returns>
    private BraintreeApiException ErrorFailure(
        BraintreeOperation operation, HttpStatusCode status, BraintreeErrorWire error)
    {
        var errorClass = BraintreeWire.ReadErrorClass(error.Extensions?.ErrorClass);
        var code = BraintreeErrorCodes.Read(error.Extensions?.LegacyCode);
        _logger.LogWarning(
            "Braintree {Operation} answered an error of class {ErrorClass} {ErrorCode}", operation, errorClass, code);
        return new BraintreeApiException(operation, FailureOf(errorClass), status, code);
    }

    /// <summary>
    /// Tells which kind of failure a fault of the shared HTTP steps is.
    /// </summary>
    /// <param name="fault">The fault.</param>
    /// <returns>The failure kind.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="fault"/> is not a defined fault.</exception>
    private static BraintreeFailureKind FailureOf(PluginHttpFault fault)
    {
        return fault switch
        {
            PluginHttpFault.Transport => BraintreeFailureKind.ConnectionFailed,
            PluginHttpFault.TimedOut => BraintreeFailureKind.Timeout,
            PluginHttpFault.TooLarge => BraintreeFailureKind.UnreadableAnswer,
            PluginHttpFault.UnexpectedHost => BraintreeFailureKind.RedirectedAway,
            _ => throw new ArgumentOutOfRangeException(nameof(fault), fault, "Unknown HTTP fault."),
        };
    }

    /// <summary>
    /// Tells which kind of failure a failure status is, so a caller can tell a call worth repeating later from one
    /// that is refused.
    /// </summary>
    /// <param name="status">The failure status.</param>
    /// <returns>
    /// <see cref="BraintreeFailureKind.RateLimited"/> for 429, <see cref="BraintreeFailureKind.ServerError"/> for 500
    /// and above, else <see cref="BraintreeFailureKind.HttpStatus"/>. A redirect is not followed, so it is a plain
    /// status failure.
    /// </returns>
    private static BraintreeFailureKind FailureOf(HttpStatusCode status)
    {
        return status switch
        {
            HttpStatusCode.TooManyRequests => BraintreeFailureKind.RateLimited,
            >= HttpStatusCode.InternalServerError => BraintreeFailureKind.ServerError,
            _ => BraintreeFailureKind.HttpStatus,
        };
    }

    /// <summary>
    /// Tells which kind of failure an error class is.
    /// </summary>
    /// <param name="errorClass">The class read from the error.</param>
    /// <returns>The failure kind; a class the documentation does not list is an unknown error.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="errorClass"/> is not a defined class.</exception>
    private static BraintreeFailureKind FailureOf(BraintreeErrorClass errorClass)
    {
        return errorClass switch
        {
            BraintreeErrorClass.Authentication => BraintreeFailureKind.Unauthenticated,
            BraintreeErrorClass.Authorization => BraintreeFailureKind.Forbidden,
            BraintreeErrorClass.NotFound => BraintreeFailureKind.NotFound,
            BraintreeErrorClass.Validation => BraintreeFailureKind.Rejected,
            BraintreeErrorClass.ResourceLimit => BraintreeFailureKind.RateLimited,
            BraintreeErrorClass.Internal or BraintreeErrorClass.ServiceAvailability => BraintreeFailureKind.ServerError,
            BraintreeErrorClass.NotImplemented
                or BraintreeErrorClass.UnsupportedClient => BraintreeFailureKind.NotSupported,
            BraintreeErrorClass.Unknown => BraintreeFailureKind.UnknownError,
            _ => throw new ArgumentOutOfRangeException(nameof(errorClass), errorClass, "Unknown error class."),
        };
    }
}
