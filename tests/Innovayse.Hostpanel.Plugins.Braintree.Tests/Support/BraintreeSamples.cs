using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

/// <summary>
/// The sample answers of the fake Braintree. They are built from objects and serialized, so a test never writes JSON by
/// hand, and they hold invented ids and amounts only.
/// </summary>
internal static class BraintreeSamples
{
    /// <summary>
    /// The GraphQL operation name of a client token call.
    /// </summary>
    public const string CreateClientToken = "CreateClientToken";

    /// <summary>
    /// The GraphQL operation name of a charge.
    /// </summary>
    public const string ChargePaymentMethod = "ChargePaymentMethod";

    /// <summary>
    /// The GraphQL operation name of a transaction search.
    /// </summary>
    public const string FindTransaction = "FindTransaction";

    /// <summary>
    /// The GraphQL operation name of the lookup of a transaction by its Braintree id.
    /// </summary>
    public const string GetTransaction = "GetTransaction";

    /// <summary>
    /// The GraphQL operation name of a refund.
    /// </summary>
    public const string RefundTransaction = "RefundTransaction";

    /// <summary>
    /// The GraphQL operation name of a reversal.
    /// </summary>
    public const string ReverseTransaction = "ReverseTransaction";

    /// <summary>
    /// The GraphQL operation name of a ping.
    /// </summary>
    public const string Ping = "Ping";

    /// <summary>
    /// The payment method nonce the tests return from the browser. It cannot work anywhere.
    /// </summary>
    public const string Nonce = "fake-valid-nonce-0001";

    /// <summary>
    /// Builds a transaction node.
    /// </summary>
    /// <param name="orderId">The order id the transaction carries.</param>
    /// <param name="status">The status word.</param>
    /// <param name="amount">The decimal text of the amount.</param>
    /// <param name="currency">The currency code of the amount.</param>
    /// <param name="refunds">The refund nodes of the transaction.</param>
    /// <returns>The node.</returns>
    public static object Transaction(
        string orderId,
        string status = "SETTLED",
        string amount = "10.00",
        string currency = "USD",
        params object[] refunds)
    {
        return new
        {
            id = "tx-0001",
            status,
            orderId,
            amount = new { value = amount, currencyIsoCode = currency },
            refunds,
        };
    }

    /// <summary>
    /// Builds a refund node.
    /// </summary>
    /// <param name="id">The id of the refund.</param>
    /// <param name="orderId">The order id of the refund.</param>
    /// <param name="amount">The decimal text of the amount.</param>
    /// <returns>The node.</returns>
    public static object Refund(string id, string orderId, string amount = "4.00")
    {
        return new { id, orderId, amount = new { value = amount, currencyIsoCode = "USD" } };
    }

    /// <summary>
    /// Builds the answer of a transaction search.
    /// </summary>
    /// <param name="nodes">The transactions that matched.</param>
    /// <returns>The JSON body.</returns>
    public static string Search(params object[] nodes)
    {
        var edges = nodes.Select(n => new { node = n });
        return Json(new { data = new { search = new { transactions = new { edges } } } });
    }

    /// <summary>
    /// Builds the answer of the lookup of an object by its id.
    /// </summary>
    /// <param name="node">The object the lookup found, or <see langword="null"/> when no object has the id.</param>
    /// <returns>The JSON body.</returns>
    public static string Node(object? node)
    {
        return Json(new { data = new { node } });
    }

    /// <summary>
    /// Builds the answer of a charge.
    /// </summary>
    /// <param name="transaction">The transaction the charge made.</param>
    /// <returns>The JSON body.</returns>
    public static string Charged(object transaction)
    {
        return Json(new { data = new { chargePaymentMethod = new { transaction } } });
    }

    /// <summary>
    /// Builds the answer of a refund.
    /// </summary>
    /// <param name="refund">The refund that was made.</param>
    /// <returns>The JSON body.</returns>
    public static string Refunded(object refund)
    {
        return Json(new { data = new { refundTransaction = new { refund } } });
    }

    /// <summary>
    /// Builds the answer of a reversal.
    /// </summary>
    /// <param name="id">The id of the transaction that was reversed.</param>
    /// <returns>The JSON body.</returns>
    public static string Reversed(string id)
    {
        return Json(new { data = new { reverseTransaction = new { reversal = new { id, status = "VOIDED" } } } });
    }

    /// <summary>
    /// Builds the answer of a reversal that holds no transaction.
    /// </summary>
    /// <returns>The JSON body.</returns>
    public static string NotReversed()
    {
        return Json(new { data = new { reverseTransaction = new { reversal = (object?)null } } });
    }

    /// <summary>
    /// Builds the answer of a ping.
    /// </summary>
    /// <param name="answer">The text the query answers.</param>
    /// <returns>The JSON body.</returns>
    public static string Pinged(string answer = "pong")
    {
        return Json(new { data = new { ping = answer } });
    }

    /// <summary>
    /// Builds the answer of a client token call.
    /// </summary>
    /// <param name="token">The client token.</param>
    /// <returns>The JSON body.</returns>
    public static string ClientToken(string token = "fake-client-token-0001")
    {
        return Json(new { data = new { createClientToken = new { clientToken = token } } });
    }

    /// <summary>
    /// Builds an error answer. The message is a sentence that quotes secrets, so a test can prove it is never read.
    /// </summary>
    /// <param name="errorClass">The error class word.</param>
    /// <param name="legacyCode">The legacy code, or <see langword="null"/> for none.</param>
    /// <returns>The JSON body.</returns>
    public static string Error(string errorClass, string? legacyCode = null)
    {
        return Json(new
        {
            data = (object?)null,
            errors = new[]
            {
                new
                {
                    message = "Secret detail " + GatewayHarness.PrivateKey,
                    extensions = new { errorClass, legacyCode },
                },
            },
        });
    }

    /// <summary>
    /// Serializes an object the way the fake Braintree answers.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The JSON text.</returns>
    private static string Json(object value)
    {
        return JsonSerializer.Serialize(value);
    }
}
