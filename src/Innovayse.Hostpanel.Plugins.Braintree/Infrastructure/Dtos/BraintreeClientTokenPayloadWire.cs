using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

/// <summary>
/// The payload of the client token operation.
/// </summary>
/// <param name="ClientToken">The client token.</param>
internal sealed record BraintreeClientTokenPayloadWire(
    [property: JsonPropertyName("clientToken")] string? ClientToken);
