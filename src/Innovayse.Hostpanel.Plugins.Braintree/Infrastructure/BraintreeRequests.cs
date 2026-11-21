using Hostpanel.Sdk.Plugins.Payment;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure;

/// <summary>
/// The GraphQL operations this plugin sends, with their variables. The text of each is fixed here and never assembled
/// from a value, so nothing a payer or a host sends can change what is asked; every value travels as a variable.
/// </summary>
internal static class BraintreeRequests
{
    /// <summary>
    /// The fields of a transaction every operation that returns one asks for.
    /// </summary>
    private const string TransactionFields =
        "id status orderId amount { value currencyIsoCode } "
        + "refunds { id orderId amount { value currencyIsoCode } }";

    /// <summary>
    /// The operation that creates a client token.
    /// </summary>
    private const string CreateClientTokenText =
        "mutation CreateClientToken($input: CreateClientTokenInput) "
        + "{ createClientToken(input: $input) { clientToken } }";

    /// <summary>
    /// The operation that charges a payment method nonce.
    /// </summary>
    private const string ChargePaymentMethodText =
        "mutation ChargePaymentMethod($input: ChargePaymentMethodInput!) "
        + "{ chargePaymentMethod(input: $input) { transaction { " + TransactionFields + " } } }";

    /// <summary>
    /// The operation that finds transactions by their order id.
    /// </summary>
    private const string FindTransactionText =
        "query FindTransaction($input: TransactionSearchInput!) "
        + "{ search { transactions(input: $input) { edges { node { " + TransactionFields + " } } } } }";

    /// <summary>
    /// The operation that refunds a transaction.
    /// </summary>
    private const string RefundTransactionText =
        "mutation RefundTransaction($input: RefundTransactionInput!) "
        + "{ refundTransaction(input: $input) { refund { id orderId amount { value currencyIsoCode } } } }";

    /// <summary>
    /// The operation that reverses a transaction that has not settled.
    /// </summary>
    private const string ReverseTransactionText =
        "mutation ReverseTransaction($input: ReverseTransactionInput!) "
        + "{ reverseTransaction(input: $input) { reversal { ... on Transaction { id status } } } }";

    /// <summary>
    /// The query that asks whether the keys work.
    /// </summary>
    private const string PingText = "query Ping { ping }";

    /// <summary>
    /// Builds the client token operation.
    /// </summary>
    /// <param name="merchantAccountId">The merchant account id, or <see langword="null"/> for the default one.</param>
    /// <returns>The request body.</returns>
    public static BraintreeGraphQlRequestWire CreateClientToken(string? merchantAccountId)
    {
        object clientToken = merchantAccountId is null
            ? new Dictionary<string, object>()
            : new Dictionary<string, object> { ["merchantAccountId"] = merchantAccountId };
        return new BraintreeGraphQlRequestWire(
            "CreateClientToken",
            CreateClientTokenText,
            new { input = new { clientToken } });
    }

    /// <summary>
    /// Builds the charge operation: a sale of the amount, captured at once.
    /// </summary>
    /// <param name="nonce">The payment method nonce.</param>
    /// <param name="reference">The reference of the payment, set as the order id.</param>
    /// <param name="amountMinor">The amount in minor units.</param>
    /// <param name="currency">The currency of the amount.</param>
    /// <param name="merchantAccountId">The merchant account id, or <see langword="null"/> for the default one.</param>
    /// <param name="descriptorName">The statement descriptor name, or <see langword="null"/> for the default.</param>
    /// <param name="deviceData">The device data for the fraud tools, or <see langword="null"/> for none.</param>
    /// <returns>The request body.</returns>
    public static BraintreeGraphQlRequestWire ChargePaymentMethod(
        string nonce,
        string reference,
        long amountMinor,
        BraintreeCurrency currency,
        string? merchantAccountId,
        string? descriptorName,
        string? deviceData)
    {
        var transaction = new Dictionary<string, object>
        {
            ["amount"] = PluginMoney.ToDecimalText(amountMinor, currency.Numeric),
            ["orderId"] = reference,
        };
        if (merchantAccountId is not null)
        {
            transaction["merchantAccountId"] = merchantAccountId;
        }

        if (descriptorName is not null)
        {
            transaction["descriptor"] = new { name = descriptorName };
        }

        if (deviceData is not null)
        {
            transaction["deviceData"] = deviceData;
        }

        return new BraintreeGraphQlRequestWire(
            "ChargePaymentMethod",
            ChargePaymentMethodText,
            new { input = new { paymentMethodId = nonce, transaction } });
    }

    /// <summary>
    /// Builds the search for the transactions that carry a reference as their order id.
    /// </summary>
    /// <param name="reference">The reference of the payment.</param>
    /// <returns>The request body.</returns>
    public static BraintreeGraphQlRequestWire FindTransaction(string reference)
    {
        return new BraintreeGraphQlRequestWire(
            "FindTransaction",
            FindTransactionText,
            new { input = new { orderId = new { @is = reference } } });
    }

    /// <summary>
    /// Builds the refund operation.
    /// </summary>
    /// <param name="transactionId">The Braintree id of the transaction.</param>
    /// <param name="amountMinor">The amount in minor units.</param>
    /// <param name="currency">The currency of the transaction.</param>
    /// <param name="refundId">The host's refund id, set as the order id of the refund.</param>
    /// <returns>The request body.</returns>
    public static BraintreeGraphQlRequestWire RefundTransaction(
        string transactionId, long amountMinor, BraintreeCurrency currency, string refundId)
    {
        return new BraintreeGraphQlRequestWire(
            "RefundTransaction",
            RefundTransactionText,
            new
            {
                input = new
                {
                    transactionId,
                    refund = new { amount = PluginMoney.ToDecimalText(amountMinor, currency.Numeric), orderId = refundId },
                },
            });
    }

    /// <summary>
    /// Builds the reversal operation, which voids a transaction that has not settled.
    /// </summary>
    /// <param name="transactionId">The Braintree id of the transaction.</param>
    /// <returns>The request body.</returns>
    public static BraintreeGraphQlRequestWire ReverseTransaction(string transactionId)
    {
        return new BraintreeGraphQlRequestWire(
            "ReverseTransaction",
            ReverseTransactionText,
            new { input = new { transactionId } });
    }

    /// <summary>
    /// Builds the ping query.
    /// </summary>
    /// <returns>The request body.</returns>
    public static BraintreeGraphQlRequestWire Ping()
    {
        return new BraintreeGraphQlRequestWire("Ping", PingText, new { });
    }
}
