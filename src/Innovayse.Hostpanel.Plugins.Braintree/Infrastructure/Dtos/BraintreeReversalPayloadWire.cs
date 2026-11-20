using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

/// <summary>
/// The payload of the reversal operation.
/// </summary>
/// <param name="Reversal">The transaction that was reversed.</param>
internal sealed record BraintreeReversalPayloadWire(
    [property: JsonPropertyName("reversal")] BraintreeReversalWire? Reversal);
