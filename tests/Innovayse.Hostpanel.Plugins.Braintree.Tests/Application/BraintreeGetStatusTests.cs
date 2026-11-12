using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Application;

/// <summary>
/// Reading the status of a payment: always from Braintree, by the reference the plugin kept on the transaction.
/// </summary>
public sealed class BraintreeGetStatusTests
{
    /// <summary>
    /// A payment with no transaction yet is pending, with the plugin's own word for it.
    /// </summary>
    [Fact]
    public async Task GetStatus_NoTransactionYet_IsPendingNotCharged()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());

        var status = await harness.Gateway.GetStatusAsync(reference, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Pending, status.State);
        Assert.Equal(BraintreeWire.NotChargedWord, status.RawStatus);
    }

    /// <summary>
    /// A transaction that carries the reference, an id, a known currency and an exact amount is paid, and the host is
    /// given the amount and the currency to compare with the invoice.
    /// </summary>
    [Fact]
    public async Task GetStatus_SettledTransaction_IsPaidWithAmountCurrencyAndId()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(
            BraintreeSamples.FindTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Search(BraintreeSamples.Transaction(reference, "SETTLED", "12.34", "EUR")));

        var status = await harness.Gateway.GetStatusAsync(reference, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Paid, status.State);
        Assert.Equal("tx-0001", status.TransactionId);
        Assert.Equal(1234, status.AmountMinor);
        Assert.Equal("978", status.Currency);
        Assert.Equal("SETTLED", status.RawStatus);
    }

    /// <summary>
    /// A paid transaction whose amount, currency or id does not check out is never reported as paid.
    /// </summary>
    /// <param name="amount">The amount text.</param>
    /// <param name="currency">The currency code.</param>
    [Theory]
    [InlineData("10.555", "USD")]
    [InlineData("ten", "USD")]
    [InlineData("0.00", "USD")]
    [InlineData("10.00", "XXX")]
    [InlineData("10.00", "usd")]
    public async Task GetStatus_PaidTransactionThatDoesNotCheckOut_IsPending(string amount, string currency)
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(
            BraintreeSamples.FindTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Search(BraintreeSamples.Transaction(reference, "SETTLED", amount, currency)));

        var status = await harness.Gateway.GetStatusAsync(reference, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Pending, status.State);
        Assert.Null(status.TransactionId);
        Assert.Contains(harness.Logger.Entries, e => e.Level == Microsoft.Extensions.Logging.LogLevel.Warning);
    }

    /// <summary>
    /// A transaction of another order is pending, whatever it says.
    /// </summary>
    [Fact]
    public async Task GetStatus_TransactionOfAnotherOrder_IsPending()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(
            BraintreeSamples.FindTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Search(BraintreeSamples.Transaction("other.AbCdEfGhIjKlMnOpQrSt-_", "SETTLED")));

        var status = await harness.Gateway.GetStatusAsync(reference, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Pending, status.State);
    }

    /// <summary>
    /// A status word that is not exactly a documented one is pending and reported as unknown, never as Braintree
    /// wrote it.
    /// </summary>
    /// <param name="word">The word.</param>
    [Theory]
    [InlineData("settled")]
    [InlineData("SETTLED_LATER")]
    [InlineData("<b>PAID</b>")]
    public async Task GetStatus_UnknownStatusWord_IsPendingAndReportedAsUnknown(string word)
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(
            BraintreeSamples.FindTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Search(BraintreeSamples.Transaction(reference, word)));

        var status = await harness.Gateway.GetStatusAsync(reference, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Pending, status.State);
        Assert.Equal(BraintreeWire.UnknownWord, status.RawStatus);
    }

    /// <summary>
    /// Statuses of a transaction that failed for good are declined.
    /// </summary>
    /// <param name="word">The documented word.</param>
    [Theory]
    [InlineData("PROCESSOR_DECLINED")]
    [InlineData("GATEWAY_REJECTED")]
    [InlineData("FAILED")]
    [InlineData("VOIDED")]
    public async Task GetStatus_FailedForGood_IsDeclined(string word)
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(
            BraintreeSamples.FindTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Search(BraintreeSamples.Transaction(reference, word)));

        var status = await harness.Gateway.GetStatusAsync(reference, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Declined, status.State);
    }

    /// <summary>
    /// A settlement that is only pending can still fail, so it is not paid yet.
    /// </summary>
    [Fact]
    public async Task GetStatus_SettlementPending_IsStillPending()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(
            BraintreeSamples.FindTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Search(BraintreeSamples.Transaction(reference, "SETTLEMENT_PENDING")));

        var status = await harness.Gateway.GetStatusAsync(reference, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Pending, status.State);
        Assert.Null(status.TransactionId);
    }

    /// <summary>
    /// More than one transaction for a reference is not a payment anybody can trust, so it throws.
    /// </summary>
    [Fact]
    public async Task GetStatus_TwoTransactionsForOneReference_Throws()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(
            BraintreeSamples.FindTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Search(
                BraintreeSamples.Transaction(reference), BraintreeSamples.Transaction(reference, "FAILED")));

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => harness.Gateway.GetStatusAsync(reference, CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.AmbiguousTransactions, failure.Kind);
    }

    /// <summary>
    /// The search asks for the exact order id.
    /// </summary>
    [Fact]
    public async Task GetStatus_TheSearch_AsksForTheExactOrderId()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());

        await harness.Gateway.GetStatusAsync(reference, CancellationToken.None);

        var request = harness.Handler.Requests.Single();
        Assert.Contains("\"is\":\"" + reference + "\"", request.Body, StringComparison.Ordinal);
    }

    /// <summary>
    /// A gateway order id that is not a reference is refused without echoing it.
    /// </summary>
    [Fact]
    public async Task GetStatus_NotAReference_ThrowsWithoutEchoingIt()
    {
        var harness = new GatewayHarness();

        var failure = await Assert.ThrowsAsync<ArgumentException>(
            () => harness.Gateway.GetStatusAsync("INV-1001", CancellationToken.None));

        Assert.DoesNotContain("INV-1001", failure.Message, StringComparison.Ordinal);
        Assert.Empty(harness.Handler.Requests);
    }
}
