using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

/// <summary>
/// The data of an answer. Each operation fills the member of its own name.
/// </summary>
/// <param name="CreateClientToken">The payload of the client token operation.</param>
/// <param name="ChargePaymentMethod">The payload of the charge operation.</param>
/// <param name="RefundTransaction">The payload of the refund operation.</param>
/// <param name="Search">The result of the transaction search.</param>
/// <param name="ReverseTransaction">The payload of the reversal operation.</param>
/// <param name="Ping">The answer of the ping query, <c>pong</c> when the keys work.</param>
/// <param name="Node">The object the node lookup found; null when no object has the id.</param>
internal sealed record BraintreeDataWire(
    [property: JsonPropertyName("createClientToken")] BraintreeClientTokenPayloadWire? CreateClientToken,
    [property: JsonPropertyName("chargePaymentMethod")] BraintreeTransactionPayloadWire? ChargePaymentMethod,
    [property: JsonPropertyName("refundTransaction")] BraintreeRefundPayloadWire? RefundTransaction,
    [property: JsonPropertyName("search")] BraintreeSearchWire? Search,
    [property: JsonPropertyName("reverseTransaction")] BraintreeReversalPayloadWire? ReverseTransaction,
    [property: JsonPropertyName("ping")] string? Ping,
    [property: JsonPropertyName("node")] BraintreeTransactionWire? Node);
