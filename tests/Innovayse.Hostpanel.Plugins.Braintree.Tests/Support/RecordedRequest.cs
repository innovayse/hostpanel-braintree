namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

/// <summary>
/// One request the plugin sent to the fake Braintree, captured for assertions.
/// </summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Host">The host the request was addressed to, for example <c>payments.braintree-api.com</c>.</param>
/// <param name="Path">The absolute path of the request, without the query.</param>
/// <param name="Operation">The name of the GraphQL operation the body carries; empty when the body names none.</param>
/// <param name="Headers">
/// Every request and content header, names compared without case, values joined with a comma.
/// </param>
/// <param name="Body">The request body text; empty when there was none.</param>
internal sealed record RecordedRequest(
    HttpMethod Method,
    string Host,
    string Path,
    string Operation,
    IReadOnlyDictionary<string, string> Headers,
    string Body);
