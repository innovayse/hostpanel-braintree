using System.Net;
using System.Net.Mime;
using System.Text;
using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

/// <summary>
/// The fake Braintree: answers canned JSON per GraphQL operation name and records every request. An operation with
/// several replies answers them in order and repeats the last one; a request for an operation nobody set up fails the
/// test loudly.
/// </summary>
internal sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    /// <summary>
    /// The queued replies per operation name.
    /// </summary>
    private readonly Dictionary<string, Queue<FakeReply>> _routes = new();

    /// <summary>
    /// The signals that tell a test a request for an operation has arrived, so a test that makes a request hang can
    /// tell when to move the clock.
    /// </summary>
    private readonly Dictionary<string, TaskCompletionSource> _arrivals = new();

    /// <summary>
    /// Gets every request received, in order.
    /// </summary>
    public List<RecordedRequest> Requests { get; } = new();

    /// <summary>
    /// Gets a task that completes when a request for an operation has arrived.
    /// </summary>
    /// <param name="operation">The GraphQL operation name.</param>
    /// <returns>The task; it completes at once when the request has already arrived.</returns>
    public Task WaitForAsync(string operation)
    {
        return ArrivalOf(operation).Task;
    }

    /// <summary>
    /// Sets up the reply an operation gives; later calls for the same operation add to its sequence.
    /// </summary>
    /// <param name="operation">The GraphQL operation name.</param>
    /// <param name="status">The status to answer.</param>
    /// <param name="body">The JSON body to answer.</param>
    public void Reply(string operation, HttpStatusCode status, string body)
    {
        Enqueue(operation, new FakeReply(status, body));
    }

    /// <summary>
    /// Sets up an operation that fails the way a broken connection does.
    /// </summary>
    /// <param name="operation">The GraphQL operation name.</param>
    /// <param name="failure">The exception the transport throws.</param>
    public void Fail(string operation, Exception failure)
    {
        Enqueue(operation, new FakeReply(HttpStatusCode.OK, string.Empty, failure));
    }

    /// <summary>
    /// Sets up an operation that is never answered: the request waits until it is cancelled.
    /// </summary>
    /// <param name="operation">The GraphQL operation name.</param>
    public void Hang(string operation)
    {
        Enqueue(operation, new FakeReply(HttpStatusCode.OK, string.Empty, Hangs: true));
    }

    /// <summary>
    /// Sets up an operation whose answer says it came from another address, as after a redirect.
    /// </summary>
    /// <param name="operation">The GraphQL operation name.</param>
    /// <param name="body">The JSON body to answer.</param>
    /// <param name="finalUri">The address the answer says it came from.</param>
    public void ReplyFrom(string operation, string body, Uri finalUri)
    {
        Enqueue(operation, new FakeReply(HttpStatusCode.OK, body, null, finalUri));
    }

    /// <summary>
    /// Sets up an operation whose answer has the given content, for a body of unknown or misstated length.
    /// </summary>
    /// <param name="operation">The GraphQL operation name.</param>
    /// <param name="status">The status to answer.</param>
    /// <param name="content">The content to answer; it can be read once.</param>
    public void ReplyWithContent(string operation, HttpStatusCode status, HttpContent content)
    {
        Enqueue(operation, new FakeReply(status, string.Empty, Content: content));
    }

    /// <summary>
    /// Counts the requests received for an operation.
    /// </summary>
    /// <param name="operation">The GraphQL operation name.</param>
    /// <returns>How many requests came.</returns>
    public int Count(string operation)
    {
        return Requests.Count(r => r.Operation == operation);
    }

    /// <summary>
    /// Answers a request from the canned routes and records it.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The canned response.</returns>
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var uri = request.RequestUri ?? throw new InvalidOperationException(
            "The plugin sent a request with no address.");
        var contentHeaders = request.Content?.Headers ?? Enumerable.Empty<KeyValuePair<string, IEnumerable<string>>>();
        var headers = request.Headers.Concat(contentHeaders)
            .ToDictionary(h => h.Key, h => string.Join(",", h.Value), StringComparer.OrdinalIgnoreCase);
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        var operation = OperationOf(body);
        Requests.Add(new RecordedRequest(request.Method, uri.Host, uri.AbsolutePath, operation, headers, body));
        ArrivalOf(operation).TrySetResult();

        if (!_routes.TryGetValue(operation, out var queue))
        {
            throw new InvalidOperationException($"The fake Braintree has no reply for '{operation}'.");
        }

        var reply = queue.Count > 1 ? queue.Dequeue() : queue.Peek();
        if (reply.Failure is not null)
        {
            throw reply.Failure;
        }

        if (reply.Hangs)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        return new HttpResponseMessage(reply.Status)
        {
            Content = reply.Content ?? new StringContent(reply.Body, Encoding.UTF8, MediaTypeNames.Application.Json),
            RequestMessage = new HttpRequestMessage(request.Method, reply.FinalUri ?? uri),
        };
    }

    /// <summary>
    /// Finds or makes the signal of an operation.
    /// </summary>
    /// <param name="operation">The GraphQL operation name.</param>
    /// <returns>The signal.</returns>
    private TaskCompletionSource ArrivalOf(string operation)
    {
        lock (_arrivals)
        {
            if (!_arrivals.TryGetValue(operation, out var arrival))
            {
                arrival = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                _arrivals[operation] = arrival;
            }

            return arrival;
        }
    }

    /// <summary>
    /// Reads the operation name from a request body.
    /// </summary>
    /// <param name="body">The request body text.</param>
    /// <returns>The operation name, or an empty text when the body names none.</returns>
    private static string OperationOf(string body)
    {
        using var document = JsonDocument.Parse(body);
        return document.RootElement.TryGetProperty("operationName", out var name)
            ? name.GetString() ?? string.Empty
            : string.Empty;
    }

    /// <summary>
    /// Adds a reply to the sequence of an operation.
    /// </summary>
    /// <param name="operation">The GraphQL operation name.</param>
    /// <param name="reply">The reply.</param>
    private void Enqueue(string operation, FakeReply reply)
    {
        if (!_routes.TryGetValue(operation, out var queue))
        {
            queue = new Queue<FakeReply>();
            _routes[operation] = queue;
        }

        queue.Enqueue(reply);
    }
}
