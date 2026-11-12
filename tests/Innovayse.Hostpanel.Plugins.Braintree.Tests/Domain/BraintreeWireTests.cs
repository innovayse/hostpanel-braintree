using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// The tables of words Braintree writes.
/// </summary>
public sealed class BraintreeWireTests
{
    /// <summary>
    /// Every documented status word reads as its status and writes back as the same word.
    /// </summary>
    /// <param name="word">The documented word.</param>
    /// <param name="statusName">The name of the status it names.</param>
    [Theory]
    [InlineData("AUTHORIZED", nameof(BraintreeTransactionStatus.Authorized))]
    [InlineData("AUTHORIZING", nameof(BraintreeTransactionStatus.Authorizing))]
    [InlineData("AUTHORIZATION_EXPIRED", nameof(BraintreeTransactionStatus.AuthorizationExpired))]
    [InlineData("FAILED", nameof(BraintreeTransactionStatus.Failed))]
    [InlineData("GATEWAY_REJECTED", nameof(BraintreeTransactionStatus.GatewayRejected))]
    [InlineData("PROCESSOR_DECLINED", nameof(BraintreeTransactionStatus.ProcessorDeclined))]
    [InlineData("SETTLED", nameof(BraintreeTransactionStatus.Settled))]
    [InlineData("SETTLEMENT_CONFIRMED", nameof(BraintreeTransactionStatus.SettlementConfirmed))]
    [InlineData("SETTLEMENT_DECLINED", nameof(BraintreeTransactionStatus.SettlementDeclined))]
    [InlineData("SETTLEMENT_PENDING", nameof(BraintreeTransactionStatus.SettlementPending))]
    [InlineData("SETTLING", nameof(BraintreeTransactionStatus.Settling))]
    [InlineData("SUBMITTED_FOR_SETTLEMENT", nameof(BraintreeTransactionStatus.SubmittedForSettlement))]
    [InlineData("VOIDED", nameof(BraintreeTransactionStatus.Voided))]
    public void ReadTransactionStatus_DocumentedWord_ReadsAndWritesBack(string word, string statusName)
    {
        var status = Enum.Parse<BraintreeTransactionStatus>(statusName);

        Assert.Equal(status, BraintreeWire.ReadTransactionStatus(word));
        Assert.Equal(word, BraintreeWire.WordOf(status));
    }

    /// <summary>
    /// A word that is not exactly a documented one is unknown, whatever its case, separator or form.
    /// </summary>
    /// <param name="word">The word.</param>
    [Theory]
    [InlineData("settled")]
    [InlineData("Settled")]
    [InlineData("SETTLED ")]
    [InlineData("SUBMITTED-FOR-SETTLEMENT")]
    [InlineData("SubmittedForSettlement")]
    [InlineData("7")]
    [InlineData("")]
    [InlineData(null)]
    public void ReadTransactionStatus_OtherWord_IsUnknown(string? word)
    {
        Assert.Equal(BraintreeTransactionStatus.Unknown, BraintreeWire.ReadTransactionStatus(word));
    }

    /// <summary>
    /// An unknown status is reported with the plugin's own word, never with the word Braintree sent.
    /// </summary>
    [Fact]
    public void WordOf_Unknown_IsThePluginsOwnWord()
    {
        Assert.Equal(BraintreeWire.UnknownWord, BraintreeWire.WordOf(BraintreeTransactionStatus.Unknown));
    }

    /// <summary>
    /// A status that is not defined is refused.
    /// </summary>
    [Fact]
    public void WordOf_UndefinedStatus_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BraintreeWire.WordOf((BraintreeTransactionStatus)99));
    }

    /// <summary>
    /// Every documented error class word reads as its class, and anything else is unknown.
    /// </summary>
    /// <param name="word">The word.</param>
    /// <param name="expectedName">The name of the class.</param>
    [Theory]
    [InlineData("AUTHENTICATION", nameof(BraintreeErrorClass.Authentication))]
    [InlineData("AUTHORIZATION", nameof(BraintreeErrorClass.Authorization))]
    [InlineData("INTERNAL", nameof(BraintreeErrorClass.Internal))]
    [InlineData("NOT_FOUND", nameof(BraintreeErrorClass.NotFound))]
    [InlineData("NOT_IMPLEMENTED", nameof(BraintreeErrorClass.NotImplemented))]
    [InlineData("RESOURCE_LIMIT", nameof(BraintreeErrorClass.ResourceLimit))]
    [InlineData("SERVICE_AVAILABILITY", nameof(BraintreeErrorClass.ServiceAvailability))]
    [InlineData("UNSUPPORTED_CLIENT", nameof(BraintreeErrorClass.UnsupportedClient))]
    [InlineData("VALIDATION", nameof(BraintreeErrorClass.Validation))]
    [InlineData("validation", nameof(BraintreeErrorClass.Unknown))]
    [InlineData("TEAPOT", nameof(BraintreeErrorClass.Unknown))]
    [InlineData(null, nameof(BraintreeErrorClass.Unknown))]
    public void ReadErrorClass_Word_ReadsExactly(string? word, string expectedName)
    {
        Assert.Equal(Enum.Parse<BraintreeErrorClass>(expectedName), BraintreeWire.ReadErrorClass(word));
    }
}
