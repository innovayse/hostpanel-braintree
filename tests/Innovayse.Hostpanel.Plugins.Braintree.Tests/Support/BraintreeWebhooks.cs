using System.Security.Cryptography;
using System.Text;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

/// <summary>
/// Builds webhook notifications the way Braintree's server libraries do in their webhook testing gateway: an XML
/// <c>notification</c>, base64 encoded with a trailing line feed, signed as
/// <c>public_key|hex(HMAC-SHA1(SHA1(private_key), payload))</c> and posted as a form with <c>bt_signature</c> and
/// <c>bt_payload</c>.
/// </summary>
internal static class BraintreeWebhooks
{
    /// <summary>
    /// Builds the payload of a transaction notification.
    /// </summary>
    /// <param name="kind">The notification kind, such as <c>transaction_settled</c>.</param>
    /// <param name="orderId">The order id of the transaction, or <see langword="null"/> for none.</param>
    /// <returns>The base64 payload.</returns>
    public static string Payload(string kind, string? orderId)
    {
        var order = orderId is null ? string.Empty : "<order-id>" + orderId + "</order-id>";
        var xml = "<notification><timestamp type=\"datetime\">2026-12-02T10:00:00Z</timestamp><kind>" + kind
            + "</kind><subject><transaction><id>txn0001</id><status>settled</status>" + order
            + "<amount>10.00</amount><currency-iso-code>USD</currency-iso-code></transaction></subject></notification>";
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(xml)) + "\n";
    }

    /// <summary>
    /// Encodes any XML document as a payload.
    /// </summary>
    /// <param name="xml">The document.</param>
    /// <returns>The base64 payload.</returns>
    public static string RawPayload(string xml)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(xml));
    }

    /// <summary>
    /// Signs a payload.
    /// </summary>
    /// <param name="payload">The payload.</param>
    /// <param name="publicKey">The public key to sign as.</param>
    /// <param name="privateKey">The private key to sign with.</param>
    /// <returns>The <c>bt_signature</c> value.</returns>
    public static string Sign(
        string payload,
        string publicKey = GatewayHarness.PublicKey,
        string privateKey = GatewayHarness.PrivateKey)
    {
        var key = SHA1.HashData(Encoding.UTF8.GetBytes(privateKey));
        var hex = Convert.ToHexString(HMACSHA1.HashData(key, Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
        return publicKey + "|" + hex;
    }

    /// <summary>
    /// Builds the form body Braintree posts.
    /// </summary>
    /// <param name="signature">The signature.</param>
    /// <param name="payload">The payload.</param>
    /// <returns>The body bytes.</returns>
    public static byte[] FormBody(string signature, string payload)
    {
        var text = "bt_signature=" + Uri.EscapeDataString(signature)
            + "&bt_payload=" + Uri.EscapeDataString(payload);
        return Encoding.UTF8.GetBytes(text);
    }
}
