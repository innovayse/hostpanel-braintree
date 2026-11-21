using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Payment;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Application;

/// <summary>
/// What the host knows about the payer and the invoice: kept when the payment is created and sent with the charge.
/// </summary>
public sealed class BraintreePayerDetailsTests
{
    /// <summary>
    /// Creates a payment from an instruction, charges it and returns the transaction input of the charge request.
    /// </summary>
    /// <param name="instruction">The instruction the host gives.</param>
    /// <returns>The <c>transaction</c> member of the charge input, as a document the test disposes.</returns>
    private static async Task<JsonDocument> ChargeAsync(PaymentInstruction instruction)
    {
        var harness = new GatewayHarness();
        var reference = (await harness.Gateway.CreatePaymentAsync(instruction, CancellationToken.None)).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        harness.Handler.Reply(
            BraintreeSamples.ChargePaymentMethod,
            HttpStatusCode.OK,
            BraintreeSamples.Charged(BraintreeSamples.Transaction(reference, "SETTLED", "10.00")));

        await harness.Gateway.CompleteAsync(
            reference,
            new Dictionary<string, string> { [BraintreeNonces.ParameterName] = BraintreeSamples.Nonce },
            CancellationToken.None);

        var charge = harness.Handler.Requests.Single(r => r.Operation == BraintreeSamples.ChargePaymentMethod);
        return JsonDocument.Parse(charge.Body);
    }

    /// <summary>
    /// Builds the instruction of a payment of ten dollars.
    /// </summary>
    /// <returns>The instruction, with no payer details and no lines.</returns>
    private static PaymentInstruction Instruction()
    {
        return new PaymentInstruction("INV-1001", 1000, GatewayHarness.ReturnUrl, "Invoice", "en");
    }

    /// <summary>
    /// The name, e-mail address and phone number of the payer are sent with the charge as the details of the customer.
    /// </summary>
    [Fact]
    public async Task Complete_PayerKnown_SendsTheCustomerDetails()
    {
        var instruction = Instruction() with
        {
            PayerEmail = "ada@example.com",
            PayerName = "Ada King Lovelace",
            PayerPhone = "+1 555 010 1234",
        };

        using var body = await ChargeAsync(instruction);

        var transaction = body.RootElement.GetProperty("variables").GetProperty("input").GetProperty("transaction");
        var details = transaction.GetProperty("customerDetails");
        Assert.Equal("Ada", details.GetProperty("firstName").GetString());
        Assert.Equal("King Lovelace", details.GetProperty("lastName").GetString());
        Assert.Equal("ada@example.com", details.GetProperty("email").GetString());
        Assert.Equal("+1 555 010 1234", details.GetProperty("phoneNumber").GetString());
    }

    /// <summary>
    /// A payer the host knows nothing about sends no customer details and no lines.
    /// </summary>
    [Fact]
    public async Task Complete_PayerUnknown_SendsNoCustomerDetailsAndNoLines()
    {
        using var body = await ChargeAsync(Instruction());

        var transaction = body.RootElement.GetProperty("variables").GetProperty("input").GetProperty("transaction");
        Assert.False(transaction.TryGetProperty("customerDetails", out _));
        Assert.False(transaction.TryGetProperty("lineItems", out _));
    }

    /// <summary>
    /// Lines that add up to the amount are kept with the payment and sent with the charge.
    /// </summary>
    [Fact]
    public async Task Complete_LinesThatAddUp_AreSentAsLineItems()
    {
        var instruction = Instruction() with
        {
            Lines = [new PaymentInvoiceLine("Hosting", 2, 300), new PaymentInvoiceLine("Domain", 1, 400)],
        };

        using var body = await ChargeAsync(instruction);

        var transaction = body.RootElement.GetProperty("variables").GetProperty("input").GetProperty("transaction");
        var items = transaction.GetProperty("lineItems").EnumerateArray().ToList();
        Assert.Equal(2, items.Count);
        Assert.Equal("Hosting", items[0].GetProperty("name").GetString());
        Assert.Equal("6.00", items[0].GetProperty("totalAmount").GetString());
        Assert.Equal("Domain", items[1].GetProperty("name").GetString());
    }

    /// <summary>
    /// Lines that do not add up to the amount are left out whole, and the payment is still charged.
    /// </summary>
    [Fact]
    public async Task Complete_LinesThatDoNotAddUp_AreLeftOut()
    {
        var instruction = Instruction() with { Lines = [new PaymentInvoiceLine("Hosting", 1, 999)] };

        using var body = await ChargeAsync(instruction);

        var transaction = body.RootElement.GetProperty("variables").GetProperty("input").GetProperty("transaction");
        Assert.False(transaction.TryGetProperty("lineItems", out _));
    }

    /// <summary>
    /// A payment kept before the details existed is still read, and is charged with none.
    /// </summary>
    [Fact]
    public async Task Complete_PaymentKeptBeforeTheDetailsExisted_IsChargedWithNone()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync()).GatewayOrderId;
        await harness.Store.SetAsync(
            "order:" + reference,
            "{\"AmountMinor\":1000,\"Currency\":\"USD\",\"ReturnUrl\":\"" + GatewayHarness.ReturnUrl + "\"}",
            TimeSpan.FromHours(1),
            CancellationToken.None);
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        harness.Handler.Reply(
            BraintreeSamples.ChargePaymentMethod,
            HttpStatusCode.OK,
            BraintreeSamples.Charged(BraintreeSamples.Transaction(reference, "SETTLED", "10.00")));

        await harness.Gateway.CompleteAsync(
            reference,
            new Dictionary<string, string> { [BraintreeNonces.ParameterName] = BraintreeSamples.Nonce },
            CancellationToken.None);

        var charge = harness.Handler.Requests.Single(r => r.Operation == BraintreeSamples.ChargePaymentMethod);
        using var body = JsonDocument.Parse(charge.Body);
        var transaction = body.RootElement.GetProperty("variables").GetProperty("input").GetProperty("transaction");
        Assert.False(transaction.TryGetProperty("customerDetails", out _));
        Assert.False(transaction.TryGetProperty("lineItems", out _));
    }
}
