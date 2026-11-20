using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Payment;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Application;

/// <summary>
/// Refunds: carried to Braintree under the host's refund id and never sent twice.
/// </summary>
public sealed class BraintreeRefundTests
{
    /// <summary>
    /// A refund id the tests use.
    /// </summary>
    private const string RefundId = "0b6f1c1e-6a4d-4c43-9d53-0a1c7d2e9f10";

    /// <summary>
    /// Starts a payment whose transaction the fake Braintree returns on a search.
    /// </summary>
    /// <param name="status">The status of the transaction.</param>
    /// <param name="refunds">The refunds the transaction already has.</param>
    /// <returns>The harness and the reference.</returns>
    private static async Task<(GatewayHarness Harness, string Reference)> StartAsync(
        string status = "SETTLED", params object[] refunds)
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(
            BraintreeSamples.FindTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Search(BraintreeSamples.Transaction(reference, status, "10.00", "USD", refunds)));
        return (harness, reference);
    }

    /// <summary>
    /// A refund of a settled transaction is sent with the host's refund id as its order id and answers the refund's id.
    /// </summary>
    [Fact]
    public async Task Refund_SettledTransaction_SendsTheRefundIdAndAnswersTheRefund()
    {
        var (harness, reference) = await StartAsync();
        harness.Handler.Reply(
            BraintreeSamples.RefundTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Refunded(BraintreeSamples.Refund("refund-0001", RefundId, "4.00")));

        var id = await harness.Gateway.RefundAsync(
            new RefundInstruction(reference, 400, RefundId, 0), CancellationToken.None);

        Assert.Equal("refund-0001", id);
        var sent = harness.Handler.Requests.Single(r => r.Operation == BraintreeSamples.RefundTransaction);
        using var body = JsonDocument.Parse(sent.Body);
        var input = body.RootElement.GetProperty("variables").GetProperty("input");
        Assert.Equal("tx-0001", input.GetProperty("transactionId").GetString());
        Assert.Equal("4.00", input.GetProperty("refund").GetProperty("amount").GetString());
        Assert.Equal(RefundId, input.GetProperty("refund").GetProperty("orderId").GetString());
    }

    /// <summary>
    /// A retry after the refund reached Braintree answers the same refund and sends nothing.
    /// </summary>
    [Fact]
    public async Task Refund_RetryOfARefundBraintreeHolds_AnswersItAndSendsNothing()
    {
        var (harness, reference) = await StartAsync("SETTLED", BraintreeSamples.Refund("refund-0001", RefundId));

        var id = await harness.Gateway.RefundAsync(
            new RefundInstruction(reference, 400, RefundId, 0), CancellationToken.None);

        Assert.Equal("refund-0001", id);
        Assert.Equal(0, harness.Handler.Count(BraintreeSamples.RefundTransaction));
    }

    /// <summary>
    /// A refund Braintree holds under another id is not this refund: only the refund id decides, so it is sent.
    /// </summary>
    [Fact]
    public async Task Refund_AnotherRefundOfTheSameAmountUnderAnotherId_IsStillSent()
    {
        var (harness, reference) = await StartAsync(
            "SETTLED", BraintreeSamples.Refund("refund-0007", "an-older-id", "4.00"));
        harness.Handler.Reply(
            BraintreeSamples.RefundTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Refunded(BraintreeSamples.Refund("refund-0008", RefundId, "4.00")));

        var id = await harness.Gateway.RefundAsync(
            new RefundInstruction(reference, 400, RefundId, 0), CancellationToken.None);

        Assert.Equal("refund-0008", id);
        Assert.Equal(1, harness.Handler.Count(BraintreeSamples.RefundTransaction));
    }

    /// <summary>
    /// A second, different refund is sent when the first is already recorded by the host.
    /// </summary>
    [Fact]
    public async Task Refund_ASecondDifferentRefund_IsSent()
    {
        var (harness, reference) = await StartAsync(
            "SETTLED", BraintreeSamples.Refund("refund-0001", "an-older-id", "4.00"));
        harness.Handler.Reply(
            BraintreeSamples.RefundTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Refunded(BraintreeSamples.Refund("refund-0002", RefundId, "3.00")));

        var id = await harness.Gateway.RefundAsync(
            new RefundInstruction(reference, 300, RefundId, 400), CancellationToken.None);

        Assert.Equal("refund-0002", id);
        Assert.Equal(1, harness.Handler.Count(BraintreeSamples.RefundTransaction));
    }

    /// <summary>
    /// A transaction that has not settled is refused with a typed reason and nothing is sent.
    /// </summary>
    /// <param name="status">The status.</param>
    [Theory]
    [InlineData("SUBMITTED_FOR_SETTLEMENT")]
    [InlineData("AUTHORIZED")]
    [InlineData("VOIDED")]
    [InlineData("MADE_UP")]
    public async Task Refund_NotSettled_IsRefusedAndSendsNothing(string status)
    {
        var (harness, reference) = await StartAsync(status);

        var refusal = await Assert.ThrowsAsync<BraintreeRefusalException>(
            () => harness.Gateway.RefundAsync(
                new RefundInstruction(reference, 400, RefundId, 0), CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.TransactionNotSettled, refusal.Kind);
        Assert.Equal(0, harness.Handler.Count(BraintreeSamples.RefundTransaction));
    }

    /// <summary>
    /// A refund past what the transaction was charged for, counting what the host already refunded, is refused.
    /// </summary>
    [Fact]
    public async Task Refund_PastTheCharge_IsRefused()
    {
        var (harness, reference) = await StartAsync();

        var refusal = await Assert.ThrowsAsync<BraintreeRefusalException>(
            () => harness.Gateway.RefundAsync(
                new RefundInstruction(reference, 700, RefundId, 400), CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.RefundExceedsPayment, refusal.Kind);
        Assert.Equal(0, harness.Handler.Count(BraintreeSamples.RefundTransaction));
    }

    /// <summary>
    /// A payment with no transaction cannot be refunded.
    /// </summary>
    [Fact]
    public async Task Refund_NoTransaction_IsRefused()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());

        var refusal = await Assert.ThrowsAsync<BraintreeRefusalException>(
            () => harness.Gateway.RefundAsync(
                new RefundInstruction(reference, 400, RefundId, 0), CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.TransactionNotFound, refusal.Kind);
    }

    /// <summary>
    /// A refund id that cannot be kept at Braintree is refused, never changed.
    /// </summary>
    [Fact]
    public async Task Refund_RefundIdThatCannotBeKept_Throws()
    {
        var (harness, reference) = await StartAsync();

        await Assert.ThrowsAsync<ArgumentException>(
            () => harness.Gateway.RefundAsync(new RefundInstruction(reference, 400, "a b", 0), CancellationToken.None));
        Assert.Empty(harness.Handler.Requests);
    }

    /// <summary>
    /// An answer that does not confirm the refund under the id that was sent is not an accepted refund.
    /// </summary>
    [Fact]
    public async Task Refund_AnswerForAnotherRefundId_IsNotAccepted()
    {
        var (harness, reference) = await StartAsync();
        harness.Handler.Reply(
            BraintreeSamples.RefundTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Refunded(BraintreeSamples.Refund("refund-0001", "another-id")));

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => harness.Gateway.RefundAsync(
                new RefundInstruction(reference, 400, RefundId, 0), CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.RefundNotAccepted, failure.Kind);
    }

    /// <summary>
    /// The overload without a refund id is refused and sends nothing, because a repeat of it could refund twice.
    /// </summary>
    [Fact]
    public async Task Refund_WithoutARefundId_IsRefusedAndSendsNothing()
    {
        var (harness, reference) = await StartAsync();

        var refusal = await Assert.ThrowsAsync<BraintreeRefusalException>(
            () => harness.Gateway.RefundAsync(reference, 100, CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.RefundIdRequired, refusal.Kind);
        Assert.DoesNotContain(harness.Handler.Requests, r => r.Operation == BraintreeSamples.RefundTransaction);
        Assert.DoesNotContain(harness.Handler.Requests, r => r.Operation == BraintreeSamples.ReverseTransaction);
    }

    /// <summary>
    /// The whole charge of a transaction that has not settled is reversed, which voids it, and the refund call is not
    /// made.
    /// </summary>
    /// <param name="status">The status of the transaction.</param>
    [Theory]
    [InlineData("SUBMITTED_FOR_SETTLEMENT")]
    [InlineData("AUTHORIZED")]
    [InlineData("SETTLEMENT_PENDING")]
    public async Task Refund_WholeChargeNotSettled_IsReversed(string status)
    {
        var (harness, reference) = await StartAsync(status);
        harness.Handler.Reply(
            BraintreeSamples.ReverseTransaction, HttpStatusCode.OK, BraintreeSamples.Reversed("tx-0001"));

        var id = await harness.Gateway.RefundAsync(
            new RefundInstruction(reference, 1000, RefundId, 0), CancellationToken.None);

        Assert.Equal("tx-0001", id);
        var sent = harness.Handler.Requests.Single(r => r.Operation == BraintreeSamples.ReverseTransaction);
        using var body = JsonDocument.Parse(sent.Body);
        Assert.Equal(
            "tx-0001",
            body.RootElement.GetProperty("variables").GetProperty("input").GetProperty("transactionId").GetString());
        Assert.Equal(0, harness.Handler.Count(BraintreeSamples.RefundTransaction));
    }

    /// <summary>
    /// A part of the charge of a transaction that has not settled is not reversed: a void takes all or nothing.
    /// </summary>
    [Fact]
    public async Task Refund_PartOfAChargeNotSettled_IsRefusedAndReversesNothing()
    {
        var (harness, reference) = await StartAsync("SUBMITTED_FOR_SETTLEMENT");

        var refusal = await Assert.ThrowsAsync<BraintreeRefusalException>(
            () => harness.Gateway.RefundAsync(
                new RefundInstruction(reference, 999, RefundId, 0), CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.TransactionNotSettled, refusal.Kind);
        Assert.Equal(0, harness.Handler.Count(BraintreeSamples.ReverseTransaction));
    }

    /// <summary>
    /// A retry after the reversal reached Braintree finds the transaction voided and answers it without a second call.
    /// </summary>
    [Fact]
    public async Task Refund_RetryOfAReversalBraintreeHolds_AnswersTheTransactionAndSendsNothing()
    {
        var (harness, reference) = await StartAsync("VOIDED");

        var id = await harness.Gateway.RefundAsync(
            new RefundInstruction(reference, 1000, RefundId, 0), CancellationToken.None);

        Assert.Equal("tx-0001", id);
        Assert.Equal(0, harness.Handler.Count(BraintreeSamples.ReverseTransaction));
        Assert.Equal(0, harness.Handler.Count(BraintreeSamples.RefundTransaction));
    }

    /// <summary>
    /// A reversal Braintree answers without a transaction is a typed failure and is never reported as done.
    /// </summary>
    [Fact]
    public async Task Refund_ReversalWithoutATransaction_IsATypedFailure()
    {
        var (harness, reference) = await StartAsync("SUBMITTED_FOR_SETTLEMENT");
        harness.Handler.Reply(
            BraintreeSamples.ReverseTransaction, HttpStatusCode.OK, BraintreeSamples.NotReversed());

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => harness.Gateway.RefundAsync(
                new RefundInstruction(reference, 1000, RefundId, 0), CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.ReversalNotAccepted, failure.Kind);
    }

    /// <summary>
    /// A refund whose call breaks is not an answer, so it throws, and the retry finds the refund if it got through.
    /// </summary>
    [Fact]
    public async Task Refund_CallBreaksThenRetried_DoesNotSendTwice()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(
            BraintreeSamples.FindTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Search(BraintreeSamples.Transaction(reference)));

        // The refund had reached Braintree before the connection broke: the retry sees it on the transaction.
        harness.Handler.Reply(
            BraintreeSamples.FindTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Search(
                BraintreeSamples.Transaction(
                    reference, "SETTLED", "10.00", "USD", BraintreeSamples.Refund("refund-0001", RefundId))));
        harness.Handler.Fail(BraintreeSamples.RefundTransaction, new HttpRequestException("connection reset"));

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => harness.Gateway.RefundAsync(
                new RefundInstruction(reference, 400, RefundId, 0), CancellationToken.None));
        var id = await harness.Gateway.RefundAsync(
            new RefundInstruction(reference, 400, RefundId, 0), CancellationToken.None);

        Assert.Equal(BraintreeFailureKind.ConnectionFailed, failure.Kind);
        Assert.Null(failure.InnerException);
        Assert.Equal("refund-0001", id);
        Assert.Equal(1, harness.Handler.Count(BraintreeSamples.RefundTransaction));
    }
}
