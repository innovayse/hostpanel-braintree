using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

/// <summary>
/// The result of a transaction search.
/// </summary>
/// <param name="Transactions">The transactions that matched.</param>
internal sealed record BraintreeSearchWire(
    [property: JsonPropertyName("transactions")] BraintreeTransactionConnectionWire? Transactions);
