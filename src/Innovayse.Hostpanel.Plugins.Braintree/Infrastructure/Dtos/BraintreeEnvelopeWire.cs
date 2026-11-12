using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

/// <summary>
/// The answer of a GraphQL call: the data, the errors, or both.
/// </summary>
/// <param name="Data">The data of the operation; absent when the call failed.</param>
/// <param name="Errors">The errors; absent or empty when the call succeeded.</param>
internal sealed record BraintreeEnvelopeWire(
    [property: JsonPropertyName("data")] BraintreeDataWire? Data,
    [property: JsonPropertyName("errors")] IReadOnlyList<BraintreeErrorWire>? Errors);
