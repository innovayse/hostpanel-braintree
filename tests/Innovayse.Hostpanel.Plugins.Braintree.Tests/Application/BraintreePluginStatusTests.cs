using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Application;

/// <summary>
/// The check behind the Test Connection button: a ping with the saved keys.
/// </summary>
public sealed class BraintreePluginStatusTests
{
    /// <summary>
    /// Keys Braintree accepts make the plugin healthy, and the detail names the environment but no key.
    /// </summary>
    [Fact]
    public async Task GetStatus_KeysAccepted_IsHealthy()
    {
        var harness = new GatewayHarness();
        harness.Handler.Reply(BraintreeSamples.Ping, HttpStatusCode.OK, BraintreeSamples.Pinged());

        var report = await harness.Gateway.GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Healthy, report.Health);
        Assert.Contains("Sandbox", report.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain(GatewayHarness.PrivateKey, report.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain(GatewayHarness.PublicKey, report.Detail, StringComparison.Ordinal);
        Assert.Equal(1, harness.Handler.Count(BraintreeSamples.Ping));
    }

    /// <summary>
    /// Keys Braintree refuses make the plugin unavailable, and the detail never repeats a key or Braintree's message.
    /// </summary>
    /// <param name="errorClass">The error class Braintree answers.</param>
    [Theory]
    [InlineData("AUTHENTICATION")]
    [InlineData("AUTHORIZATION")]
    public async Task GetStatus_KeysRefused_IsUnavailableWithoutLeaking(string errorClass)
    {
        var harness = new GatewayHarness();
        harness.Handler.Reply(BraintreeSamples.Ping, HttpStatusCode.OK, BraintreeSamples.Error(errorClass));

        var report = await harness.Gateway.GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Unavailable, report.Health);
        Assert.Contains("rejected the keys", report.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain(GatewayHarness.PrivateKey, report.Detail, StringComparison.Ordinal);
    }

    /// <summary>
    /// A Braintree that cannot be reached makes the plugin unavailable with the typed failure and nothing from the
    /// transport.
    /// </summary>
    [Fact]
    public async Task GetStatus_BraintreeUnreachable_IsUnavailable()
    {
        var harness = new GatewayHarness();
        harness.Handler.Fail(
            BraintreeSamples.Ping, new HttpRequestException("connection reset by " + GatewayHarness.PrivateKey));

        var report = await harness.Gateway.GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Unavailable, report.Health);
        Assert.Contains("ConnectionFailed", report.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain(GatewayHarness.PrivateKey, report.Detail, StringComparison.Ordinal);
    }

    /// <summary>
    /// An answer that is not a pong is not a working connection.
    /// </summary>
    [Fact]
    public async Task GetStatus_AnswerThatIsNotAPong_IsUnavailable()
    {
        var harness = new GatewayHarness();
        harness.Handler.Reply(BraintreeSamples.Ping, HttpStatusCode.OK, BraintreeSamples.Pinged("hello"));

        var report = await harness.Gateway.GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Unavailable, report.Health);
    }

    /// <summary>
    /// A missing key makes the plugin unavailable without a call to Braintree.
    /// </summary>
    [Fact]
    public async Task GetStatus_MissingKey_IsUnavailableAndCallsNothing()
    {
        var harness = new GatewayHarness(
            new Dictionary<string, string?> { [BraintreeConfigKeys.PrivateKey] = null });

        var report = await harness.Gateway.GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Unavailable, report.Health);
        Assert.Contains(BraintreeConfigKeys.PrivateKey, report.Detail, StringComparison.Ordinal);
        Assert.Empty(harness.Handler.Requests);
    }
}
