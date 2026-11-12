using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Payment;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Application;

/// <summary>
/// Starting a payment: a browser step that points at the checkout page, with nothing sent to Braintree.
/// </summary>
public sealed class BraintreeCreatePaymentTests
{
    /// <summary>
    /// The session is a browser step whose page is the checkout route on the origin of the return address.
    /// </summary>
    [Fact]
    public async Task CreatePayment_ValidInstruction_AnswersABrowserStepToTheCheckoutPage()
    {
        var harness = new GatewayHarness();

        var session = await harness.CreatePaymentAsync();

        Assert.Equal(PaymentSessionKind.BrowserStep, session.Kind);
        Assert.Null(session.FormPost);
        Assert.True(BraintreeOrderReferences.IsValid(session.GatewayOrderId));
        Assert.StartsWith("INV-1001.", session.GatewayOrderId, StringComparison.Ordinal);
        Assert.Equal(
            "https://panel.example.com/api/plugins/braintree/callback/checkout?order="
            + Uri.EscapeDataString(session.GatewayOrderId),
            session.RedirectUrl);
    }

    /// <summary>
    /// Nothing is sent to Braintree when a payment is created; the client token is made on the payer's visit.
    /// </summary>
    [Fact]
    public async Task CreatePayment_ValidInstruction_SendsNothingToBraintree()
    {
        var harness = new GatewayHarness();

        await harness.CreatePaymentAsync();

        Assert.Empty(harness.Handler.Requests);
    }

    /// <summary>
    /// Two payments of the same order have different references, so the page of one cannot open the other.
    /// </summary>
    [Fact]
    public async Task CreatePayment_TheSameOrderTwice_GivesTwoReferences()
    {
        var harness = new GatewayHarness();

        var first = await harness.CreatePaymentAsync();
        var second = await harness.CreatePaymentAsync();

        Assert.NotEqual(first.GatewayOrderId, second.GatewayOrderId);
    }

    /// <summary>
    /// The payment waits in the store for a day and no longer.
    /// </summary>
    [Fact]
    public async Task CreatePayment_TheKeptPayment_ExpiresAfterADay()
    {
        var harness = new GatewayHarness();
        var session = await harness.CreatePaymentAsync();
        var key = "order:" + session.GatewayOrderId;

        Assert.NotNull(await harness.Store.GetAsync(key, CancellationToken.None));
        await harness.Store.AdvanceAsync(TimeSpan.FromHours(25));

        Assert.Null(await harness.Store.GetAsync(key, CancellationToken.None));
    }

    /// <summary>
    /// A return address that is not https is refused, because the nonce comes back in its query.
    /// </summary>
    [Fact]
    public async Task CreatePayment_ReturnUrlNotHttps_Throws()
    {
        var harness = new GatewayHarness();
        var instruction = new PaymentInstruction("INV-1", 1000, "http://panel.example.com/return", null, "en");

        await Assert.ThrowsAsync<ArgumentException>(
            () => harness.Gateway.CreatePaymentAsync(instruction, CancellationToken.None));
    }

    /// <summary>
    /// An amount that is not above zero is refused.
    /// </summary>
    /// <param name="amount">The amount.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task CreatePayment_AmountNotPositive_Throws(long amount)
    {
        var harness = new GatewayHarness();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => harness.CreatePaymentAsync(amount));
    }

    /// <summary>
    /// A payment is refused at once, with a message that names the setting, when a key is missing.
    /// </summary>
    [Fact]
    public async Task CreatePayment_PrivateKeyMissing_RefusesWithTheSettingNamed()
    {
        var harness = new GatewayHarness(new Dictionary<string, string?> { [BraintreeConfigKeys.PrivateKey] = null });

        var refusal = await Assert.ThrowsAsync<BraintreeRefusalException>(() => harness.CreatePaymentAsync());

        Assert.Equal(BraintreeFailureKind.SettingMissing, refusal.Kind);
        Assert.Contains(BraintreeConfigKeys.PrivateKey, refusal.Message, StringComparison.Ordinal);
    }
}
