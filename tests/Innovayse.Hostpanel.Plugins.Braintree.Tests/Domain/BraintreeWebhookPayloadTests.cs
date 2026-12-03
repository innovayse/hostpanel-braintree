using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// Reading a verified webhook payload.
/// </summary>
public sealed class BraintreeWebhookPayloadTests
{
    /// <summary>
    /// A transaction notification answers its kind and the order id of its transaction.
    /// </summary>
    [Fact]
    public void Parse_TransactionNotification_AnswersKindAndOrderId()
    {
        var notification = BraintreeWebhookPayload.Parse(
            BraintreeWebhooks.Payload("transaction_settled", "INV-1001.abc"));

        Assert.NotNull(notification);
        Assert.Equal("transaction_settled", notification!.Kind);
        Assert.Equal("INV-1001.abc", notification.OrderId);
    }

    /// <summary>
    /// A notification without a transaction, such as the <c>check</c> kind, answers no order id.
    /// </summary>
    [Fact]
    public void Parse_CheckNotification_AnswersNoOrderId()
    {
        var notification = BraintreeWebhookPayload.Parse(
            BraintreeWebhooks.RawPayload("<notification><kind>check</kind><subject/></notification>"));

        Assert.NotNull(notification);
        Assert.Null(notification!.OrderId);
    }

    /// <summary>
    /// Text that is not base64, a document that is not a notification, one without a kind, and a document type
    /// declaration (the start of an entity expansion or external entity attack) are unreadable.
    /// </summary>
    [Theory]
    [InlineData("<notification><subject/></notification>")]
    [InlineData("<other><kind>check</kind></other>")]
    [InlineData("<!DOCTYPE n [<!ENTITY x SYSTEM \"file:///etc/passwd\">]><notification><kind>&x;</kind></notification>")]
    public void Parse_UnreadableDocument_IsNull(string xml)
    {
        Assert.Null(BraintreeWebhookPayload.Parse(BraintreeWebhooks.RawPayload(xml)));
    }

    /// <summary>
    /// A payload that is not base64 is unreadable.
    /// </summary>
    [Fact]
    public void Parse_NotBase64_IsNull()
    {
        Assert.Null(BraintreeWebhookPayload.Parse("not base64!"));
    }
}
