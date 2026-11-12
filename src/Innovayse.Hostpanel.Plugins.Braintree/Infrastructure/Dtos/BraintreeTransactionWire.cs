using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

/// <summary>
/// A transaction as Braintree writes it.
/// </summary>
/// <param name="Id">The id of the transaction.</param>
/// <param name="Status">The status word.</param>
/// <param name="OrderId">The order id of the transaction.</param>
/// <param name="Amount">The amount charged.</param>
/// <param name="Refunds">The refunds made against the transaction.</param>
internal sealed record BraintreeTransactionWire(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("orderId")] string? OrderId,
    [property: JsonPropertyName("amount")] BraintreeAmountWire? Amount,
    [property: JsonPropertyName("refunds")] IReadOnlyList<BraintreeRefundWire?>? Refunds);
