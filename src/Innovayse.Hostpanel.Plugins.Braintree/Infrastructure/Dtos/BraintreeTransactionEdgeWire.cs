using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

/// <summary>
/// One match of a transaction search.
/// </summary>
/// <param name="Node">The transaction.</param>
internal sealed record BraintreeTransactionEdgeWire(
    [property: JsonPropertyName("node")] BraintreeTransactionWire? Node);
