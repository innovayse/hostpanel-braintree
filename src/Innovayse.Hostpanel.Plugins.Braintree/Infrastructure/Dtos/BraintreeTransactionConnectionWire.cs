using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

/// <summary>
/// A page of matching transactions.
/// </summary>
/// <param name="Edges">The matches.</param>
internal sealed record BraintreeTransactionConnectionWire(
    [property: JsonPropertyName("edges")] IReadOnlyList<BraintreeTransactionEdgeWire>? Edges);
