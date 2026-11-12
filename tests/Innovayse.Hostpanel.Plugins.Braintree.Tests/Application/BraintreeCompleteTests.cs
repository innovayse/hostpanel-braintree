using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Application;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Application;

/// <summary>
/// Completing a payment from the return request: the nonce is charged once, and only for the amount the plugin kept.
/// </summary>
public sealed class BraintreeCompleteTests
{
    /// <summary>
    /// The return parameters of a payer who completed the card form.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> WithNonce = new Dictionary<string, string>
    {
        [BraintreeNonces.ParameterName] = BraintreeSamples.Nonce,
    };

    /// <summary>
    /// The nonce is charged for the kept amount, and the transaction it makes is reported as paid with its amount, its
    /// currency and its id.
    /// </summary>
    [Fact]
    public async Task Complete_ValidNonce_ChargesOnceAndReportsPaid()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync(1050)).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        harness.Handler.Reply(
            BraintreeSamples.ChargePaymentMethod,
            HttpStatusCode.OK,
            BraintreeSamples.Charged(BraintreeSamples.Transaction(reference, "SUBMITTED_FOR_SETTLEMENT", "10.50")));

        var status = await harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Paid, status.State);
        Assert.Equal("tx-0001", status.TransactionId);
        Assert.Equal(1050, status.AmountMinor);
        Assert.Equal("840", status.Currency);
        Assert.Equal("SUBMITTED_FOR_SETTLEMENT", status.RawStatus);
        Assert.Equal(1, harness.Handler.Count(BraintreeSamples.ChargePaymentMethod));
    }

    /// <summary>
    /// The charge carries the kept amount and the reference as the order id, the nonce as the payment method, and the
    /// keys only in the authorization header.
    /// </summary>
    [Fact]
    public async Task Complete_ValidNonce_SendsTheKeptAmountTheReferenceAndTheNonce()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync(1050)).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        harness.Handler.Reply(
            BraintreeSamples.ChargePaymentMethod,
            HttpStatusCode.OK,
            BraintreeSamples.Charged(BraintreeSamples.Transaction(reference, "SETTLED", "10.50")));

        await harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None);

        var charge = harness.Handler.Requests.Single(r => r.Operation == BraintreeSamples.ChargePaymentMethod);
        using var body = JsonDocument.Parse(charge.Body);
        var input = body.RootElement.GetProperty("variables").GetProperty("input");
        Assert.Equal(BraintreeSamples.Nonce, input.GetProperty("paymentMethodId").GetString());
        Assert.Equal("10.50", input.GetProperty("transaction").GetProperty("amount").GetString());
        Assert.Equal(reference, input.GetProperty("transaction").GetProperty("orderId").GetString());
        Assert.False(input.GetProperty("transaction").TryGetProperty("merchantAccountId", out _));
        Assert.DoesNotContain(GatewayHarness.PrivateKey, charge.Body, StringComparison.Ordinal);
    }

    /// <summary>
    /// A payer who returns twice is not charged twice: the transaction of the first return is answered.
    /// </summary>
    [Fact]
    public async Task Complete_AfterAnEarlierCharge_AnswersTheTransactionAndChargesNothing()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync(1000)).GatewayOrderId;
        harness.Handler.Reply(
            BraintreeSamples.FindTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Search(BraintreeSamples.Transaction(reference, "SETTLED")));

        var status = await harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Paid, status.State);
        Assert.Equal(0, harness.Handler.Count(BraintreeSamples.ChargePaymentMethod));
    }

    /// <summary>
    /// A payer who comes back without a nonce, or with one that cannot be a nonce, has paid nothing.
    /// </summary>
    /// <param name="value">The value of the parameter, or <see langword="null"/> for none.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("has space")]
    [InlineData("<script>")]
    public async Task Complete_NoUsableNonce_StaysPendingAndChargesNothing(string? value)
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        IReadOnlyDictionary<string, string> parameters = value is null
            ? new Dictionary<string, string>()
            : new Dictionary<string, string> { [BraintreeNonces.ParameterName] = value };

        var status = await harness.Gateway.CompleteAsync(reference, parameters, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Pending, status.State);
        Assert.Equal(BraintreeWire.NotChargedWord, status.RawStatus);
        Assert.Equal(0, harness.Handler.Count(BraintreeSamples.ChargePaymentMethod));
    }

    /// <summary>
    /// A payment the plugin no longer keeps, such as one past its day, is never charged, because its amount is unknown.
    /// </summary>
    [Fact]
    public async Task Complete_PaymentNoLongerKept_StaysPendingAndChargesNothing()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        await harness.Store.AdvanceAsync(TimeSpan.FromHours(25));
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());

        var status = await harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Pending, status.State);
        Assert.Equal(0, harness.Handler.Count(BraintreeSamples.ChargePaymentMethod));
    }

    /// <summary>
    /// The kept payment is forgotten once it is charged, so the checkout page stops working for it.
    /// </summary>
    [Fact]
    public async Task Complete_AfterTheCharge_ForgetsTheKeptPayment()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        harness.Handler.Reply(
            BraintreeSamples.ChargePaymentMethod,
            HttpStatusCode.OK,
            BraintreeSamples.Charged(BraintreeSamples.Transaction(reference)));

        await harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None);

        Assert.Null(await harness.Store.GetAsync("order:" + reference, CancellationToken.None));
    }

    /// <summary>
    /// A transaction the issuer declined is reported as declined and credits nothing.
    /// </summary>
    [Fact]
    public async Task Complete_DeclinedTransaction_ReportsDeclined()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        harness.Handler.Reply(
            BraintreeSamples.ChargePaymentMethod,
            HttpStatusCode.OK,
            BraintreeSamples.Charged(BraintreeSamples.Transaction(reference, "PROCESSOR_DECLINED")));

        var status = await harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Declined, status.State);
        Assert.Null(status.TransactionId);
        Assert.Null(status.AmountMinor);
    }

    /// <summary>
    /// A nonce Braintree documents as already used or expired says nothing about money an earlier attempt may have
    /// moved, so with no transaction to be found the payment stays pending and is not declined.
    /// </summary>
    /// <param name="code">The documented code.</param>
    [Theory]
    [InlineData(BraintreeErrorCodes.NonceAlreadyUsed)]
    [InlineData(BraintreeErrorCodes.NonceUnknownOrExpired)]
    public async Task Complete_DocumentedNonceRefusal_StaysPendingNotDeclined(string code)
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        harness.Handler.Reply(
            BraintreeSamples.ChargePaymentMethod, HttpStatusCode.OK, BraintreeSamples.Error("VALIDATION", code));

        var status = await harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Pending, status.State);
        Assert.Equal(BraintreeWire.NonceRefusedWord, status.RawStatus);
    }

    /// <summary>
    /// A second request that races the first one finds the nonce used up, and answers the transaction the first made.
    /// </summary>
    [Fact]
    public async Task Complete_NonceUsedUpByARacingRequest_AnswersTheTransactionThatRequestMade()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        harness.Handler.Reply(
            BraintreeSamples.FindTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Search(BraintreeSamples.Transaction(reference, "SETTLING")));
        harness.Handler.Reply(
            BraintreeSamples.ChargePaymentMethod,
            HttpStatusCode.OK,
            BraintreeSamples.Error("VALIDATION", BraintreeErrorCodes.NonceAlreadyUsed));

        var status = await harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Paid, status.State);
    }

    /// <summary>
    /// A second return that arrives while a charge of the same payment is under way, with another nonce, never
    /// charges: it answers pending.
    /// </summary>
    [Fact]
    public async Task Complete_AnotherChargeIsUnderWay_AnswersPendingAndChargesNothing()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        await harness.Store.SetAsync(
            "claim:" + reference, "1", BraintreePendingOrderStore.ClaimDuration, CancellationToken.None);

        var status = await harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Pending, status.State);
        Assert.Equal(0, harness.Handler.Count(BraintreeSamples.ChargePaymentMethod));
    }

    /// <summary>
    /// The claim is given up after the charge, and it also expires on its own.
    /// </summary>
    [Fact]
    public async Task Complete_AfterTheCharge_ReleasesTheClaim()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        harness.Handler.Reply(
            BraintreeSamples.ChargePaymentMethod, HttpStatusCode.OK, BraintreeSamples.Error("INTERNAL"));

        await Assert.ThrowsAsync<BraintreeApiException>(
            () => harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None));

        Assert.Null(await harness.Store.GetAsync("claim:" + reference, CancellationToken.None));
    }

    /// <summary>
    /// A transaction charged for another amount or currency than the one kept is never reported as paid.
    /// </summary>
    /// <param name="amount">The amount the transaction carries.</param>
    /// <param name="currency">The currency the transaction carries.</param>
    [Theory]
    [InlineData("11.00", "USD")]
    [InlineData("10.00", "EUR")]
    public async Task Complete_ChargedForAnotherAmountOrCurrency_IsPendingWithAWarning(string amount, string currency)
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync(1000)).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        harness.Handler.Reply(
            BraintreeSamples.ChargePaymentMethod,
            HttpStatusCode.OK,
            BraintreeSamples.Charged(BraintreeSamples.Transaction(reference, "SETTLED", amount, currency)));

        var status = await harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Pending, status.State);
        Assert.Null(status.TransactionId);
        Assert.Contains(harness.Logger.Entries, e => e.Level == Microsoft.Extensions.Logging.LogLevel.Warning);
    }

    /// <summary>
    /// A validation error whose code the plugin does not know is an unknown outcome, so it throws and declines nothing.
    /// </summary>
    [Fact]
    public async Task Complete_ValidationErrorWithAnUnlistedCode_ThrowsAndDeclinesNothing()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        harness.Handler.Reply(
            BraintreeSamples.ChargePaymentMethod, HttpStatusCode.OK, BraintreeSamples.Error("VALIDATION", "81501"));

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.Rejected, failure.Kind);
        Assert.Equal("81501", failure.ErrorCode);
    }

    /// <summary>
    /// A charge that times out may or may not have moved money, so it throws and the kept payment stays for the retry.
    /// </summary>
    [Fact]
    public async Task Complete_ChargeTimesOut_ThrowsAndKeepsThePayment()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        harness.Handler.Hang(BraintreeSamples.ChargePaymentMethod);

        var pending = harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None);
        await harness.Handler.WaitForAsync(BraintreeSamples.ChargePaymentMethod);
        harness.Clock.Advance(TimeSpan.FromSeconds(31));
        var failure = await Assert.ThrowsAsync<BraintreeApiException>(() => pending);

        Assert.Equal(BraintreeFailureKind.Timeout, failure.Kind);
        Assert.NotNull(await harness.Store.GetAsync("order:" + reference, CancellationToken.None));
    }

    /// <summary>
    /// A transaction that carries another order id is never believed, whatever status it has.
    /// </summary>
    [Fact]
    public async Task Complete_TransactionOfAnotherOrder_IsPendingNotPaid()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(
            BraintreeSamples.FindTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Search(BraintreeSamples.Transaction("INV-9999.AbCdEfGhIjKlMnOpQrSt-_", "SETTLED")));

        var status = await harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Pending, status.State);
        Assert.Null(status.TransactionId);
    }

    /// <summary>
    /// A gateway order id that is not a reference of this plugin is refused without echoing it.
    /// </summary>
    [Fact]
    public async Task Complete_NotAReference_ThrowsWithoutEchoingIt()
    {
        var harness = new GatewayHarness();

        var failure = await Assert.ThrowsAsync<ArgumentException>(
            () => harness.Gateway.CompleteAsync("secret-looking-text", WithNonce, CancellationToken.None));

        Assert.DoesNotContain("secret-looking-text", failure.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Neither the keys nor the nonce reach a log line or an exception message.
    /// </summary>
    [Fact]
    public async Task Complete_AFailedCharge_LeaksNeitherKeysNorNonce()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        harness.Handler.Reply(
            BraintreeSamples.ChargePaymentMethod, HttpStatusCode.OK, BraintreeSamples.Error("INTERNAL"));

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None));

        var everything = failure.Message + string.Join('\n', harness.Logger.Entries.Select(e => e.Message));
        Assert.DoesNotContain(GatewayHarness.PrivateKey, everything, StringComparison.Ordinal);
        Assert.DoesNotContain(GatewayHarness.PublicKey, everything, StringComparison.Ordinal);
        Assert.DoesNotContain(BraintreeSamples.Nonce, everything, StringComparison.Ordinal);
        Assert.DoesNotContain(reference, everything, StringComparison.Ordinal);
        Assert.Null(failure.InnerException);
    }

    /// <summary>
    /// A currency the plugin does not offer in the kept payment stops the charge before it is sent.
    /// </summary>
    [Fact]
    public async Task Complete_KeptPaymentInAnUnlistedCurrency_RefusesBeforeCharging()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        await harness.Store.SetAsync(
            "order:" + reference,
            JsonSerializer.Serialize(
                new { AmountMinor = 1000, Currency = "XXX", ReturnUrl = GatewayHarness.ReturnUrl }),
            CancellationToken.None);
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());

        var refusal = await Assert.ThrowsAsync<BraintreeRefusalException>(
            () => harness.Gateway.CompleteAsync(reference, WithNonce, CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.UnsupportedCurrency, refusal.Kind);
        Assert.Equal(0, harness.Handler.Count(BraintreeSamples.ChargePaymentMethod));
    }
}
