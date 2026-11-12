using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

/// <summary>
/// The payload of the refund operation.
/// </summary>
/// <param name="Refund">The refund that was made.</param>
internal sealed record BraintreeRefundPayloadWire(
    [property: JsonPropertyName("refund")] BraintreeRefundWire? Refund);
