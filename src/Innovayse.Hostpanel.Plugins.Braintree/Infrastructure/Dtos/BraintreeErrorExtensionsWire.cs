using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

/// <summary>
/// The machine readable part of an error.
/// </summary>
/// <param name="ErrorClass">The documented class of the error.</param>
/// <param name="LegacyCode">The legacy numeric code of the error, as text.</param>
internal sealed record BraintreeErrorExtensionsWire(
    [property: JsonPropertyName("errorClass")] string? ErrorClass,
    [property: JsonPropertyName("legacyCode")] string? LegacyCode);
