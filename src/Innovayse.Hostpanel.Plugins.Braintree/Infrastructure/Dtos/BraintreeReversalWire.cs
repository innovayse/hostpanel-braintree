using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

/// <summary>
/// The transaction a reversal made, as Braintree writes it.
/// </summary>
/// <param name="Id">The id of the reversed transaction.</param>
/// <param name="Status">The status word of the transaction after the reversal.</param>
internal sealed record BraintreeReversalWire(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("status")] string? Status);
