using Hostpanel.Sdk.Plugins.Host;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

/// <summary>
/// A host that can be asked to read a payment again and records every request. Every other member refuses, so a test
/// fails loudly if a webhook ever reads anything else of the host.
/// </summary>
internal sealed class RecordingPaymentHost : IPluginHostPaymentApi
{
    /// <summary>
    /// Gets the gateway order ids the plugin asked the host to read, in order.
    /// </summary>
    public List<string> ReadRequests { get; } = new();

    /// <inheritdoc/>
    public Task RequestOrderReadAsync(string gatewayOrderId, CancellationToken ct)
    {
        ReadRequests.Add(gatewayOrderId);
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<PluginClientProfile?> GetProfileAsync(CancellationToken ct)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc/>
    public Task<IReadOnlyList<PluginClientService>> ListServicesAsync(CancellationToken ct)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc/>
    public Task<IReadOnlyList<PluginClientInvoice>> ListInvoicesAsync(CancellationToken ct)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc/>
    public Task<PluginSshAccess> IssueSshAccessAsync(int serviceId, string label, CancellationToken ct)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc/>
    public Task RevokeSshAccessAsync(int serviceId, Guid keyId, CancellationToken ct)
    {
        throw new NotSupportedException();
    }
}
