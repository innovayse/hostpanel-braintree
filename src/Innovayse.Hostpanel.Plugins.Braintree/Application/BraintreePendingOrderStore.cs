using System.Text.Json;
using Hostpanel.Sdk.Plugins.Store;

namespace Innovayse.Hostpanel.Plugins.Braintree.Application;

/// <summary>
/// Keeps the payments that wait for the payer in the plugin's own store. An entry lives for a day and is removed when
/// the payment is charged, so the store, whose size the host limits, holds only the payments in flight.
/// </summary>
internal sealed class BraintreePendingOrderStore
{
    /// <summary>
    /// How long a payment waits for its payer before the store forgets it.
    /// </summary>
    public static readonly TimeSpan Retention = TimeSpan.FromHours(24);

    /// <summary>
    /// The start of every key, which keeps this plugin's keys apart from any other use of its store.
    /// </summary>
    private const string KeyPrefix = "order:";

    /// <summary>
    /// The plugin's own store.
    /// </summary>
    private readonly IPluginStore _store;

    /// <summary>
    /// Initializes the store.
    /// </summary>
    /// <param name="store">The plugin's own store, which the host provides.</param>
    public BraintreePendingOrderStore(IPluginStore store)
    {
        _store = store;
    }

    /// <summary>
    /// Keeps a payment. A store that can expire an entry is asked to; one that cannot keeps it until it is removed.
    /// </summary>
    /// <param name="reference">The reference of the payment.</param>
    /// <param name="order">The payment.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the payment is kept.</returns>
    public async Task SaveAsync(string reference, BraintreePendingOrder order, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(order);
        if (_store is IPluginStoreAdvanced advanced)
        {
            await advanced.SetAsync(KeyPrefix + reference, json, Retention, ct);
            return;
        }

        await _store.SetAsync(KeyPrefix + reference, json, ct);
    }

    /// <summary>
    /// Finds a payment that waits for its payer.
    /// </summary>
    /// <param name="reference">The reference of the payment.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The payment, or <see langword="null"/> when none is kept or the entry cannot be read.</returns>
    public async Task<BraintreePendingOrder?> FindAsync(string reference, CancellationToken ct)
    {
        var json = await _store.GetAsync(KeyPrefix + reference, ct);
        if (json is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<BraintreePendingOrder>(json);
        }
        catch (JsonException)
        {
            // An entry this plugin did not write is treated as no entry.
            return null;
        }
    }

    /// <summary>
    /// Forgets a payment, because it was charged.
    /// </summary>
    /// <param name="reference">The reference of the payment.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the payment is forgotten.</returns>
    public async Task RemoveAsync(string reference, CancellationToken ct)
    {
        await _store.RemoveAsync(KeyPrefix + reference, ct);
    }
}
