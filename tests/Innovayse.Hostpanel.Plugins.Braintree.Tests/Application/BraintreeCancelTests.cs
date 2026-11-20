using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Application;

/// <summary>
/// Cancelling a payment that waits for its payer: it comes off the checkout page, and a payment that is charged or
/// being charged is never cancelled.
/// </summary>
public sealed class BraintreeCancelTests
{
    /// <summary>
    /// The return parameters of a payer who completed the card form.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> WithNonce = new Dictionary<string, string>
    {
        [BraintreeNonces.ParameterName] = BraintreeSamples.Nonce,
    };

    /// <summary>
    /// A payment that waits is forgotten, so the checkout page of an old link no longer opens, and nothing is sent to
    /// Braintree.
    /// </summary>
    [Fact]
    public async Task Cancel_AWaitingPayment_IsForgottenAndSendsNothing()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;

        var result = await harness.Gateway.CancelPaymentAsync(reference, CancellationToken.None);

        Assert.Equal(PaymentCancelOutcome.Cancelled, result.Outcome);
        Assert.Null(result.GatewayReference);
        Assert.Empty(harness.Handler.Requests);
        Assert.Null(await harness.Store.GetAsync("order:" + reference, CancellationToken.None));
    }

    /// <summary>
    /// A cancelled payment cannot be charged, because its amount is no longer kept.
    /// </summary>
    [Fact]
    public async Task Cancel_ThenAReturnWithANonce_ChargesNothing()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        await harness.Gateway.CancelPaymentAsync(reference, CancellationToken.None);
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());

        var status = await harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Pending, status.State);
        Assert.Equal(0, harness.Handler.Count(BraintreeSamples.ChargePaymentMethod));
    }

    /// <summary>
    /// A repeat of the cancel is answered as already cancelled.
    /// </summary>
    [Fact]
    public async Task Cancel_Twice_AnswersAlreadyCancelledTheSecondTime()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());

        await harness.Gateway.CancelPaymentAsync(reference, CancellationToken.None);
        var second = await harness.Gateway.CancelPaymentAsync(reference, CancellationToken.None);

        Assert.Equal(PaymentCancelOutcome.AlreadyCancelled, second.Outcome);
    }

    /// <summary>
    /// A payment that already has a transaction is not cancellable, and its transaction id is answered.
    /// </summary>
    [Fact]
    public async Task Cancel_AChargedPayment_IsNotCancellable()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        await harness.Store.RemoveAsync("order:" + reference, CancellationToken.None);
        harness.Handler.Reply(
            BraintreeSamples.FindTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Search(BraintreeSamples.Transaction(reference, "SETTLED")));

        var result = await harness.Gateway.CancelPaymentAsync(reference, CancellationToken.None);

        Assert.Equal(PaymentCancelOutcome.NotCancellable, result.Outcome);
        Assert.Equal("tx-0001", result.GatewayReference);
    }

    /// <summary>
    /// A payment that is being charged right now is not cancellable, and it stays kept for the charge.
    /// </summary>
    [Fact]
    public async Task Cancel_WhileAChargeHoldsTheClaim_IsNotCancellableAndKeepsThePayment()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        await harness.Store.SetIfAbsentAsync(
            "claim:" + reference, "1", TimeSpan.FromMinutes(2), CancellationToken.None);

        var result = await harness.Gateway.CancelPaymentAsync(reference, CancellationToken.None);

        Assert.Equal(PaymentCancelOutcome.NotCancellable, result.Outcome);
        Assert.NotNull(await harness.Store.GetAsync("order:" + reference, CancellationToken.None));
        Assert.Empty(harness.Handler.Requests);
    }

    /// <summary>
    /// The claim a cancel takes is given up, so a later charge of the same payment is not blocked.
    /// </summary>
    [Fact]
    public async Task Cancel_AfterwardsTheClaimIsFree()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;

        await harness.Gateway.CancelPaymentAsync(reference, CancellationToken.None);

        Assert.True(
            await harness.Store.SetIfAbsentAsync(
                "claim:" + reference, "1", TimeSpan.FromMinutes(2), CancellationToken.None));
    }

    /// <summary>
    /// A gateway order id that is not a reference of this plugin is refused before the store is touched.
    /// </summary>
    [Fact]
    public async Task Cancel_NotAReference_Throws()
    {
        var harness = new GatewayHarness();

        await Assert.ThrowsAsync<ArgumentException>(
            () => harness.Gateway.CancelPaymentAsync("not a reference", CancellationToken.None));
        Assert.Empty(harness.Handler.Requests);
    }
}
