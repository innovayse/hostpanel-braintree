using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

/// <summary>
/// The payload of the charge operation.
/// </summary>
/// <param name="Transaction">The transaction the charge made.</param>
internal sealed record BraintreeTransactionPayloadWire(
    [property: JsonPropertyName("transaction")] BraintreeTransactionWire? Transaction);
