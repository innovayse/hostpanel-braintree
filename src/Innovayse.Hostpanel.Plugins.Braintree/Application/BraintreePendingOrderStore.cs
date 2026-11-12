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
    /// How long a claim on a payment lasts. It only keeps a parallel charge out while one charge is made, so it is
    /// short and a charge that never finishes cannot block the payment for long.
    /// </summary>
    public static readonly TimeSpan ClaimDuration = TimeSpan.FromMinutes(2);

    /// <summary>
    /// The start of every key of a waiting payment, which keeps this plugin's keys apart from any other use of its
    /// store.
    /// </summary>
    private const string KeyPrefix = "order:";

    /// <summary>
    /// The start of every key of a claim.
    /// </summary>
    private const string ClaimPrefix = "claim:";

    /// <summary>
    /// The value a claim holds; only its existence matters.
    /// </summary>
    private const string ClaimValue = "1";

    /// <summary>
    /// The plugin's own store, the kind the host gives that can expire an entry and set one only if it is absent.
    /// </summary>
    private readonly IPluginStoreAdvanced _store;

    /// <summary>
    /// Initializes the store.
    /// </summary>
    /// <param name="store">The plugin's own store, which the host provides.</param>
    public BraintreePendingOrderStore(IPluginStoreAdvanced store)
    {
        _store = store;
    }

    /// <summary>
    /// Keeps a payment for <see cref="Retention"/>.
    /// </summary>
    /// <param name="reference">The reference of the payment.</param>
    /// <param name="order">The payment.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the payment is kept.</returns>
    public async Task SaveAsync(string reference, BraintreePendingOrder order, CancellationToken ct)
    {
        await _store.SetAsync(KeyPrefix + reference, JsonSerializer.Serialize(order), Retention, ct);
    }

    /// <summary>
    /// Claims the right to charge a payment. Exactly one of several concurrent callers gets it.
    /// </summary>
    /// <param name="reference">The reference of the payment.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <see langword="true"/> for the one caller that may charge; <see langword="false"/> for the others.
    /// </returns>
    public async Task<bool> TryClaimAsync(string reference, CancellationToken ct)
    {
        return await _store.SetIfAbsentAsync(ClaimPrefix + reference, ClaimValue, ClaimDuration, ct);
    }

    /// <summary>
    /// Gives a claim up, once the charge is over.
    /// </summary>
    /// <param name="reference">The reference of the payment.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the claim is gone.</returns>
    public async Task ReleaseClaimAsync(string reference, CancellationToken ct)
    {
        await _store.RemoveAsync(ClaimPrefix + reference, ct);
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
