using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Application;

/// <summary>
/// What a charge carries besides the nonce and the amount: the device data of the payer and the statement descriptor.
/// </summary>
public sealed class BraintreeChargeOptionsTests
{
    /// <summary>
    /// A statement descriptor name the tests use.
    /// </summary>
    private const string Descriptor = "ACME*HOSTING";

    /// <summary>
    /// Charges a payment and returns the transaction input of the charge request.
    /// </summary>
    /// <param name="harness">The harness the payment is made in.</param>
    /// <param name="parameters">The return parameters of the payer.</param>
    /// <returns>The <c>transaction</c> member of the charge input, as a document the test disposes.</returns>
    private static async Task<JsonDocument> ChargeAsync(
        GatewayHarness harness, IReadOnlyDictionary<string, string> parameters)
    {
        var reference = (await harness.CreatePaymentAsync(1050)).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        harness.Handler.Reply(
            BraintreeSamples.ChargePaymentMethod,
            HttpStatusCode.OK,
            BraintreeSamples.Charged(BraintreeSamples.Transaction(reference, "SETTLED", "10.50")));

        await harness.Gateway.CompleteAsync(reference, parameters, CancellationToken.None);

        var charge = harness.Handler.Requests.Single(r => r.Operation == BraintreeSamples.ChargePaymentMethod);
        return JsonDocument.Parse(charge.Body);
    }

    /// <summary>
    /// The device data the browser brought back is sent with the charge.
    /// </summary>
    [Fact]
    public async Task Complete_WithDeviceData_SendsItWithTheCharge()
    {
        var parameters = new Dictionary<string, string>
        {
            [BraintreeNonces.ParameterName] = BraintreeSamples.Nonce,
            [BraintreeDeviceData.ParameterName] = "{\"device_session_id\":\"abc\"}",
        };

        using var body = await ChargeAsync(new GatewayHarness(), parameters);

        var transaction = body.RootElement.GetProperty("variables").GetProperty("input").GetProperty("transaction");
        Assert.Equal("{\"device_session_id\":\"abc\"}", transaction.GetProperty("deviceData").GetString());
    }

    /// <summary>
    /// Device data of an unexpected shape is dropped, and the payment is still charged.
    /// </summary>
    /// <param name="value">The device data the payer's browser sent.</param>
    [Theory]
    [InlineData("")]
    [InlineData("line\nbreak")]
    public async Task Complete_WithBadDeviceData_DropsItAndStillCharges(string value)
    {
        var parameters = new Dictionary<string, string>
        {
            [BraintreeNonces.ParameterName] = BraintreeSamples.Nonce,
            [BraintreeDeviceData.ParameterName] = value,
        };

        using var body = await ChargeAsync(new GatewayHarness(), parameters);

        var transaction = body.RootElement.GetProperty("variables").GetProperty("input").GetProperty("transaction");
        Assert.False(transaction.TryGetProperty("deviceData", out _));
    }

    /// <summary>
    /// A charge with no device data carries none, and no descriptor while none is set.
    /// </summary>
    [Fact]
    public async Task Complete_WithoutDeviceDataOrDescriptor_SendsNeither()
    {
        var parameters = new Dictionary<string, string> { [BraintreeNonces.ParameterName] = BraintreeSamples.Nonce };

        using var body = await ChargeAsync(new GatewayHarness(), parameters);

        var transaction = body.RootElement.GetProperty("variables").GetProperty("input").GetProperty("transaction");
        Assert.False(transaction.TryGetProperty("deviceData", out _));
        Assert.False(transaction.TryGetProperty("descriptor", out _));
    }

    /// <summary>
    /// The statement descriptor the administrator set is sent with the charge.
    /// </summary>
    [Fact]
    public async Task Complete_WithADescriptorSetting_SendsTheDescriptorName()
    {
        var harness = new GatewayHarness(
            new Dictionary<string, string?> { [BraintreeConfigKeys.DescriptorName] = Descriptor });
        var parameters = new Dictionary<string, string> { [BraintreeNonces.ParameterName] = BraintreeSamples.Nonce };

        using var body = await ChargeAsync(harness, parameters);

        var transaction = body.RootElement.GetProperty("variables").GetProperty("input").GetProperty("transaction");
        Assert.Equal(Descriptor, transaction.GetProperty("descriptor").GetProperty("name").GetString());
    }

    /// <summary>
    /// A descriptor setting Braintree would not accept is refused when the payment is created, with a typed reason, so
    /// the administrator hears of it before a payer does.
    /// </summary>
    [Fact]
    public async Task Create_WithABadDescriptorSetting_IsRefusedBeforeAnyCall()
    {
        var harness = new GatewayHarness(
            new Dictionary<string, string?> { [BraintreeConfigKeys.DescriptorName] = "no star here" });

        var refusal = await Assert.ThrowsAsync<BraintreeRefusalException>(() => harness.CreatePaymentAsync());

        Assert.Equal(BraintreeFailureKind.SettingInvalid, refusal.Kind);
        Assert.Empty(harness.Handler.Requests);
    }

    /// <summary>
    /// The state of a payment charged with device data is the state of any other.
    /// </summary>
    [Fact]
    public async Task Complete_WithDeviceData_ReportsPaid()
    {
        var harness = new GatewayHarness();
        var reference = (await harness.CreatePaymentAsync(1050)).GatewayOrderId;
        harness.Handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Search());
        harness.Handler.Reply(
            BraintreeSamples.ChargePaymentMethod,
            HttpStatusCode.OK,
            BraintreeSamples.Charged(BraintreeSamples.Transaction(reference, "SETTLED", "10.50")));

        var status = await harness.Gateway.CompleteAsync(
            reference,
            new Dictionary<string, string>
            {
                [BraintreeNonces.ParameterName] = BraintreeSamples.Nonce,
                [BraintreeDeviceData.ParameterName] = "{\"device_session_id\":\"abc\"}",
            },
            CancellationToken.None);

        Assert.Equal(GatewayPaymentState.Paid, status.State);
    }
}
