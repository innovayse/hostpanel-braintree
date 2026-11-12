using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

/// <summary>
/// The body of a GraphQL call: the named operation, its text and its variables.
/// </summary>
/// <param name="OperationName">The name of the operation in the text.</param>
/// <param name="Query">The text of the operation.</param>
/// <param name="Variables">The variables of the operation, serialized as they are.</param>
internal sealed record BraintreeGraphQlRequestWire(
    [property: JsonPropertyName("operationName")] string OperationName,
    [property: JsonPropertyName("query")] string Query,
    [property: JsonPropertyName("variables")] object Variables);
