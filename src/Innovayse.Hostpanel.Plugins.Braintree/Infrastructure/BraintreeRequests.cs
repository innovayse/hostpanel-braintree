using System.Globalization;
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
    /// The kind of a line item that is a sale, as Braintree's <c>TransactionLineItemType</c> writes it.
    /// </summary>
    private const string SaleLineItemKind = "DEBIT";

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
    /// The query that reads one transaction by its Braintree id; an id of any other kind of object answers an object
    /// with no fields, which the reader refuses.
    /// </summary>
    private const string GetTransactionText =
        "query GetTransaction($id: ID!) { node(id: $id) { ... on Transaction { " + TransactionFields + " } } }";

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
    /// <param name="charge">The sale: the nonce, the reference as the order id, the amount and what is kept about it.</param>
    /// <param name="merchantAccountId">The merchant account id, or <see langword="null"/> for the default one.</param>
    /// <param name="descriptorName">The statement descriptor name, or <see langword="null"/> for the default.</param>
    /// <returns>The request body.</returns>
    public static BraintreeGraphQlRequestWire ChargePaymentMethod(
        BraintreeCharge charge, string? merchantAccountId, string? descriptorName)
    {
        var transaction = new Dictionary<string, object>
        {
            ["amount"] = PluginMoney.ToDecimalText(charge.AmountMinor, charge.Currency.Numeric),
            ["orderId"] = charge.Reference,
        };
        if (merchantAccountId is not null)
        {
            transaction["merchantAccountId"] = merchantAccountId;
        }

        if (descriptorName is not null)
        {
            transaction["descriptor"] = new { name = descriptorName };
        }

        if (charge.DeviceData is not null)
        {
            transaction["deviceData"] = charge.DeviceData;
        }

        if (charge.Customer is not null)
        {
            transaction["customerDetails"] = CustomerDetails(charge.Customer);
        }

        if (charge.Lines is not null)
        {
            transaction["lineItems"] = charge.Lines.Select(line => LineItem(line, charge.Currency)).ToList();
        }

        return new BraintreeGraphQlRequestWire(
            "ChargePaymentMethod",
            ChargePaymentMethodText,
            new { input = new { paymentMethodId = charge.Nonce, transaction } });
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
    /// Builds the lookup of one transaction by its Braintree id.
    /// </summary>
    /// <param name="transactionId">The Braintree id of the transaction.</param>
    /// <returns>The request body.</returns>
    public static BraintreeGraphQlRequestWire GetTransaction(string transactionId)
    {
        return new BraintreeGraphQlRequestWire(
            "GetTransaction",
            GetTransactionText,
            new { id = transactionId });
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

    /// <summary>
    /// Builds the details of the payer a transaction stores for the fraud tools; only a member that is known is sent.
    /// </summary>
    /// <param name="customer">What is known about the payer.</param>
    /// <returns>The <c>customerDetails</c> object.</returns>
    private static Dictionary<string, object> CustomerDetails(BraintreeCustomerDetails customer)
    {
        var details = new Dictionary<string, object>();
        if (customer.FirstName is not null)
        {
            details["firstName"] = customer.FirstName;
        }

        if (customer.LastName is not null)
        {
            details["lastName"] = customer.LastName;
        }

        if (customer.Email is not null)
        {
            details["email"] = customer.Email;
        }

        if (customer.PhoneNumber is not null)
        {
            details["phoneNumber"] = customer.PhoneNumber;
        }

        return details;
    }

    /// <summary>
    /// Builds one line item of a sale.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="currency">The currency of the amounts.</param>
    /// <returns>The line item object.</returns>
    private static Dictionary<string, object> LineItem(BraintreeLineItem line, BraintreeCurrency currency)
    {
        return new Dictionary<string, object>
        {
            ["name"] = line.Name,
            ["kind"] = SaleLineItemKind,
            ["quantity"] = line.Quantity.ToString(CultureInfo.InvariantCulture),
            ["unitAmount"] = PluginMoney.ToDecimalText(line.UnitAmountMinor, currency.Numeric),
            ["totalAmount"] = PluginMoney.ToDecimalText(line.TotalMinor(), currency.Numeric),
        };
    }
}
