using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

/// <summary>
/// A refund as Braintree writes it.
/// </summary>
/// <param name="Id">The id of the refund.</param>
/// <param name="OrderId">The order id of the refund.</param>
/// <param name="Amount">The amount refunded.</param>
internal sealed record BraintreeRefundWire(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("orderId")] string? OrderId,
    [property: JsonPropertyName("amount")] BraintreeAmountWire? Amount);
