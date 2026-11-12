using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

/// <summary>
/// One error of an answer. Its message is never read: it is Braintree's text and may repeat what was sent.
/// </summary>
/// <param name="Extensions">The machine readable part of the error.</param>
internal sealed record BraintreeErrorWire(
    [property: JsonPropertyName("extensions")] BraintreeErrorExtensionsWire? Extensions);
