using Hostpanel.Sdk.Base;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Hostpanel.Sdk.Plugins.Payment;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.Braintree.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Braintree.Application;

/// <summary>
/// Braintree payment gateway plugin. A payment is a browser step: the payer opens a checkout page the plugin serves
/// as a callback route, completes the card form of Braintree's Drop-in there, and the host hands the resulting payment
/// method nonce back to <see cref="CompleteAsync"/>, which charges it once. The status is always read from Braintree,
/// by the reference the plugin kept on the transaction, and a payment is paid only when that transaction carries the
/// reference, an id, an amount and a currency. A refund carries the host's refund id to Braintree as its order id and
/// looks for it first, so a repeated refund is never sent twice; the whole charge of a transaction that has not
/// settled is reversed instead, which voids it. A payment that waits for its payer can be cancelled, and the check
/// behind the Test Connection button pings Braintree with the keys. A webhook is verified by its <c>bt_signature</c>
/// and only asks the host to read the payment again; it never marks a payment paid, because every state is read from
/// Braintree on request. Configured from the admin Integrations page through the
/// <c>integration:braintree:*</c> settings.
/// </summary>
public sealed class BraintreePaymentGateway
    : PaymentGatewayBase, IPaymentReturnPlugin, IPaymentCancelPlugin, IPluginEndpoints, IPluginStatus
{
    /// <summary>
    /// The plugin id as declared in plugin.json.
    /// </summary>
    public const string PluginId = "braintree";

    /// <summary>
    /// The currency used until an administrator picks another.
    /// </summary>
    private const string DefaultCurrency = "USD";

    /// <summary>
    /// Structured logger, also passed through to the API client.
    /// </summary>
    private readonly ILogger<BraintreePaymentGateway> _logger;

    /// <summary>
    /// HTTP client used for every call to Braintree.
    /// </summary>
    private readonly HttpClient _http;

    /// <summary>
    /// The clock the deadline of every call to Braintree runs on.
    /// </summary>
    private readonly TimeProvider _clock;

    /// <summary>
    /// The payments that wait for their payer, kept in the plugin's own store.
    /// </summary>
    private readonly BraintreePendingOrderStore _orders;

    /// <summary>
    /// Initializes the gateway; called by the plugin activator through its public constructor.
    /// </summary>
    /// <param name="configuration">Composed configuration carrying the integration settings.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="httpClientFactory">Factory for the outbound HTTP client.</param>
    /// <param name="store">The plugin's own store, which the host provides to a plugin that asks for it.</param>
    /// <exception cref="BraintreeRefusalException">
    /// The store cannot expire an entry or set one only if absent.
    /// </exception>
    public BraintreePaymentGateway(
        IConfiguration configuration,
        ILogger<BraintreePaymentGateway> logger,
        IHttpClientFactory httpClientFactory,
        IPluginStore store)
        : this(
            configuration,
            logger,
            httpClientFactory.CreateClient(PluginId),
            RequireAdvanced(store),
            TimeProvider.System)
    {
    }

    /// <summary>
    /// Test seam: initializes the gateway with an explicit HTTP client and clock. Internal on purpose, so the activator
    /// only ever sees the factory constructor (a bare <see cref="HttpClient"/> is not registered for injection).
    /// </summary>
    /// <param name="configuration">Composed configuration carrying the integration settings.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="httpClient">HTTP client used for Braintree calls.</param>
    /// <param name="store">The plugin's own store, of the kind that can expire an entry and claim a key.</param>
    /// <param name="clock">The clock the deadline of every call runs on.</param>
    internal BraintreePaymentGateway(
        IConfiguration configuration,
        ILogger<BraintreePaymentGateway> logger,
        HttpClient httpClient,
        IPluginStoreAdvanced store,
        TimeProvider clock)
        : base(PluginId, configuration, logger)
    {
        _logger = logger;
        _http = httpClient;
        _clock = clock;
        _orders = new BraintreePendingOrderStore(store);
    }

    /// <inheritdoc/>
    public string CurrencyCode => ConfiguredCurrency().Numeric;

    /// <inheritdoc/>
    /// <remarks>
    /// Nothing is sent to Braintree here. The payment is kept in the plugin's store and the payer is sent to the
    /// checkout page, which makes a client token for the visit, because a token expires.
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// The return URL is not an absolute https address, or the order number is empty.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">The amount is not above zero.</exception>
    /// <exception cref="BraintreeRefusalException">A setting is missing or unusable.</exception>
    public async Task<PaymentSession> CreatePaymentAsync(PaymentInstruction instruction, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(instruction);

        // https only: the payer is sent back to this address with the nonce in its query, so it must not travel in
        // clear.
        if (!Uri.TryCreate(instruction.ReturnUrl, UriKind.Absolute, out var returnUri)
            || returnUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new ArgumentException("The return URL must be an absolute https address.", nameof(instruction));
        }

        RequirePositiveAmount(instruction.AmountMinor, nameof(instruction));
        var currency = ConfiguredCurrency();

        // Fail now, with a message the administrator can act on, instead of on the payer's page.
        _ = ReadOptions();

        var reference = BraintreeOrderReferences.Create(instruction.OrderNumber, BraintreeOrderReferences.NewSuffix());
        var pending = new BraintreePendingOrder(
            instruction.AmountMinor,
            currency.Alpha,
            instruction.ReturnUrl,
            BraintreeCustomers.From(instruction.PayerName, instruction.PayerEmail, instruction.PayerPhone),
            BraintreeLineItems.From(instruction.Lines, instruction.AmountMinor));
        await _orders.SaveAsync(reference, pending, ct);
        return new PaymentSession(
            reference, BraintreeRoutes.CheckoutUrl(returnUri, reference), null, PaymentSessionKind.BrowserStep);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Idempotent. A transaction that already carries the reference is answered as it is, and nothing is charged.
    /// The charge is made under a short claim on the reference, so two concurrent returns of one payment, with two
    /// nonces, never charge twice: the one that does not get the claim answers pending and the status read decides.
    /// The transaction a charge made must carry the amount and the currency the plugin kept, or the payment stays
    /// pending with a warning and is never reported as paid.
    /// </remarks>
    /// <exception cref="ArgumentException">The gateway order id is not a reference this plugin made.</exception>
    /// <exception cref="BraintreeApiException">Braintree refused the call or could not be reached.</exception>
    /// <exception cref="BraintreeRefusalException">A setting is missing or unusable.</exception>
    public async Task<GatewayPaymentStatus> CompleteAsync(
        string gatewayOrderId, IReadOnlyDictionary<string, string> returnParameters, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(returnParameters);
        RequireReference(gatewayOrderId);
        var api = CreateClient();

        var existing = await api.FindTransactionAsync(gatewayOrderId, ct);
        if (existing is not null)
        {
            return BraintreeTransactionStatusMapper.Map(existing, gatewayOrderId, _logger);
        }

        // A payer who comes back without a usable nonce has paid nothing; the payment stays open.
        if (!returnParameters.TryGetValue(BraintreeNonces.ParameterName, out var nonce)
            || !BraintreeNonces.IsWellFormed(nonce))
        {
            return NotCharged();
        }

        var order = await _orders.FindAsync(gatewayOrderId, ct);
        if (order is null || !await _orders.TryClaimAsync(gatewayOrderId, ct))
        {
            return NotCharged();
        }

        // Device data is a hint for the fraud tools: one of an unexpected shape is dropped and the charge goes on.
        var deviceData = returnParameters.TryGetValue(BraintreeDeviceData.ParameterName, out var collected)
            && BraintreeDeviceData.IsWellFormed(collected)
                ? collected
                : null;

        var currency = BraintreeCurrencies.FromAlpha(order.Currency)
            ?? throw new BraintreeRefusalException(
                BraintreeFailureKind.UnsupportedCurrency, "Braintree: the payment was made in a currency not offered.");
        try
        {
            // A call that finished between the first look and the claim has already made the transaction.
            var made = await api.FindTransactionAsync(gatewayOrderId, ct);
            if (made is not null)
            {
                return BraintreeTransactionStatusMapper.Map(made, gatewayOrderId, _logger);
            }

            var status = await ChargeAsync(api, nonce, deviceData, gatewayOrderId, order, currency, ct);
            await _orders.RemoveAsync(gatewayOrderId, ct);
            return status;
        }
        finally
        {
            await _orders.ReleaseClaimAsync(gatewayOrderId, CancellationToken.None);
        }
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentException">The gateway order id is not a reference this plugin made.</exception>
    /// <exception cref="BraintreeApiException">Braintree refused the call or could not be reached.</exception>
    public async Task<GatewayPaymentStatus> GetStatusAsync(string gatewayOrderId, CancellationToken ct)
    {
        RequireReference(gatewayOrderId);
        var transaction = await CreateClient().FindTransactionAsync(gatewayOrderId, ct);
        return transaction is null
            ? NotCharged()
            : BraintreeTransactionStatusMapper.Map(transaction, gatewayOrderId, _logger);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The host's <see cref="RefundInstruction.RefundId"/> is kept at Braintree as the order id of the refund, and a
    /// retry looks for a refund of the transaction that carries it before it sends anything, so a refund that
    /// reached Braintree is answered again and never sent twice. Only that id decides: the amounts already refunded
    /// only bound the total.
    /// </remarks>
    /// <exception cref="ArgumentException">The refund id cannot be kept at Braintree.</exception>
    public async Task<string> RefundAsync(RefundInstruction instruction, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(instruction);
        ArgumentOutOfRangeException.ThrowIfNegative(instruction.AlreadyRefundedMinor);
        if (!BraintreeOrderReferences.IsValidRefundId(instruction.RefundId))
        {
            throw new ArgumentException("The refund id cannot be kept at Braintree.", nameof(instruction));
        }

        return await RefundCoreAsync(
            instruction.GatewayOrderId,
            instruction.TransactionId,
            instruction.AmountMinor,
            instruction.RefundId,
            instruction.AlreadyRefundedMinor,
            ct);
    }

    /// <inheritdoc/>
    /// <exception cref="BraintreeRefusalException">A setting is missing or unusable.</exception>
    /// <exception cref="BraintreeApiException">Braintree refused the call or could not be reached.</exception>
    public async Task<PluginReply> HandleAsync(PluginCall call, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(call);

        // The settings are read per call, since the administrator may change them while the plugin is loaded.
        if (call.Route == BraintreeRoutes.WebhookRoute)
        {
            var options = ReadOptions();
            var webhook = new BraintreeWebhookEndpoint(
                new BraintreeWebhookSignature(options.PublicKey, options.PrivateKey), _logger);
            return await webhook.HandleAsync(call, ct);
        }

        var endpoint = new BraintreeCheckoutEndpoint(
            CreateClient(), _orders, new BraintreeCheckoutPage(), ReadFeatures());
        return await endpoint.HandleAsync(call, ct);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Takes the payment off the checkout page, so an invoice that was cancelled cannot still be paid on an old page
    /// within the day the plugin keeps it. A payment that already has a transaction, or that is being charged right
    /// now, cannot be cancelled: a refund is the way back. A repeat answers
    /// <see cref="PaymentCancelOutcome.AlreadyCancelled"/>.
    /// </remarks>
    /// <exception cref="ArgumentException">The gateway order id is not a reference this plugin made.</exception>
    /// <exception cref="BraintreeApiException">Braintree refused the call or could not be reached.</exception>
    public async Task<PaymentCancelResult> CancelPaymentAsync(string gatewayOrderId, CancellationToken ct)
    {
        RequireReference(gatewayOrderId);

        // The claim is the one a charge takes, so a payment that is being charged is not taken off the page under it.
        if (!await _orders.TryClaimAsync(gatewayOrderId, ct))
        {
            return new PaymentCancelResult(PaymentCancelOutcome.NotCancellable, null);
        }

        try
        {
            if (await _orders.FindAsync(gatewayOrderId, ct) is not null)
            {
                await _orders.RemoveAsync(gatewayOrderId, ct);
                return new PaymentCancelResult(PaymentCancelOutcome.Cancelled, null);
            }

            // No waiting payment: it was cancelled, it expired, or it was charged.
            var transaction = await CreateClient().FindTransactionAsync(gatewayOrderId, ct);
            return transaction is null
                ? new PaymentCancelResult(PaymentCancelOutcome.AlreadyCancelled, null)
                : new PaymentCancelResult(PaymentCancelOutcome.NotCancellable, transaction.Id);
        }
        finally
        {
            await _orders.ReleaseClaimAsync(gatewayOrderId, CancellationToken.None);
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The check behind the Test Connection button: it pings Braintree with the saved keys, so a wrong key or a key of
    /// the other environment shows as unavailable. A missing or unusable setting is unavailable too. The detail never
    /// carries a key or a vendor body.
    /// </remarks>
    public async Task<PluginStatusReport> GetStatusAsync(CancellationToken ct)
    {
        BraintreeClientOptions options;
        try
        {
            options = ReadOptions();
        }
        catch (BraintreeRefusalException ex)
        {
            return new PluginStatusReport(PluginHealth.Unavailable, ex.Message);
        }

        try
        {
            await new BraintreeApiClient(_http, options, _logger, _clock).PingAsync(ct);
        }
        catch (BraintreeApiException ex)
            when (ex.Kind is BraintreeFailureKind.Unauthenticated or BraintreeFailureKind.Forbidden)
        {
            return new PluginStatusReport(
                PluginHealth.Unavailable, $"Braintree rejected the keys for the {options.Mode} environment.");
        }
        catch (BraintreeApiException ex)
        {
            return new PluginStatusReport(PluginHealth.Unavailable, $"Braintree could not be asked: {ex.Message}");
        }

        return new PluginStatusReport(
            PluginHealth.Healthy, $"Braintree accepted the keys for the {options.Mode} environment.");
    }

    /// <summary>
    /// Builds the status of a payment that has no transaction yet.
    /// </summary>
    /// <returns>A pending status with the plugin's own word for it.</returns>
    private static GatewayPaymentStatus NotCharged()
    {
        return new GatewayPaymentStatus(GatewayPaymentState.Pending, null, BraintreeWire.NotChargedWord);
    }

    /// <summary>
    /// Refuses an amount that is not above zero.
    /// </summary>
    /// <param name="amountMinor">The amount in minor units.</param>
    /// <param name="paramName">The name of the parameter the amount came in.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="amountMinor"/> is zero or negative.</exception>
    private static void RequirePositiveAmount(long amountMinor, string paramName)
    {
        if (amountMinor <= 0)
        {
            throw new ArgumentOutOfRangeException(paramName, amountMinor, "An amount must be positive.");
        }
    }

    /// <summary>
    /// Refuses a gateway order id that is not a reference this plugin made. The message does not repeat it, because the
    /// reference opens the checkout page of the payment.
    /// </summary>
    /// <param name="gatewayOrderId">The id the host sent.</param>
    /// <exception cref="ArgumentException">The id is not a reference.</exception>
    private static void RequireReference(string gatewayOrderId)
    {
        if (!BraintreeOrderReferences.IsValid(gatewayOrderId))
        {
            throw new ArgumentException(
                "The gateway order id is not a Braintree payment reference.", nameof(gatewayOrderId));
        }
    }

    /// <summary>
    /// Charges the nonce and maps the transaction. A nonce Braintree documents as unusable is the payer's payment
    /// failing, not an unknown outcome; any other failure throws, because the money may or may not have moved.
    /// </summary>
    /// <param name="api">The Braintree port.</param>
    /// <param name="nonce">The payment method nonce.</param>
    /// <param name="deviceData">The device data for the fraud tools, or <see langword="null"/> for none.</param>
    /// <param name="reference">The reference of the payment.</param>
    /// <param name="order">The payment as it was created.</param>
    /// <param name="currency">The currency of the payment.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The status of the payment after the charge.</returns>
    private async Task<GatewayPaymentStatus> ChargeAsync(
        IBraintreeApi api,
        string nonce,
        string? deviceData,
        string reference,
        BraintreePendingOrder order,
        BraintreeCurrency currency,
        CancellationToken ct)
    {
        try
        {
            var transaction = await api.ChargeAsync(
                new BraintreeCharge(
                    nonce, reference, order.AmountMinor, currency, deviceData, order.Customer, order.Lines),
                ct);
            return RequireOrderMatch(
                BraintreeTransactionStatusMapper.Map(transaction, reference, _logger), order, currency);
        }
        catch (BraintreeApiException ex)
            when (ex.Kind == BraintreeFailureKind.Rejected && BraintreeErrorCodes.IsNonceRefusal(ex.ErrorCode))
        {
            _logger.LogInformation("Braintree refused the payment method nonce: error code {ErrorCode}", ex.ErrorCode);

            // A refused nonce says nothing about money that an earlier attempt may have moved, and the search can lag,
            // so the payment is not declined here: it stays pending and the status read decides.
            var made = await api.FindTransactionAsync(reference, ct);
            return made is null
                ? new GatewayPaymentStatus(GatewayPaymentState.Pending, null, BraintreeWire.NonceRefusedWord)
                : BraintreeTransactionStatusMapper.Map(made, reference, _logger);
        }
    }

    /// <summary>
    /// Keeps a payment from being reported as paid when the transaction the charge made is not for what the plugin
    /// kept.
    /// </summary>
    /// <param name="status">The mapped status of the transaction.</param>
    /// <param name="order">The payment as it was created.</param>
    /// <param name="currency">The currency of the payment.</param>
    /// <returns>The status as it is, or a pending one when it is paid for another amount or currency.</returns>
    private GatewayPaymentStatus RequireOrderMatch(
        GatewayPaymentStatus status, BraintreePendingOrder order, BraintreeCurrency currency)
    {
        if (status.State != GatewayPaymentState.Paid
            || (status.AmountMinor == order.AmountMinor && status.Currency == currency.Numeric))
        {
            return status;
        }

        _logger.LogWarning("Braintree charged an amount or currency other than the one kept, so it is not paid");
        return new GatewayPaymentStatus(GatewayPaymentState.Pending, null, status.RawStatus);
    }

    /// <summary>
    /// Takes the store the host gave as the kind the plugin needs.
    /// </summary>
    /// <param name="store">The store.</param>
    /// <returns>The same store, as the advanced kind.</returns>
    /// <exception cref="BraintreeRefusalException">The store is not the advanced kind.</exception>
    private static IPluginStoreAdvanced RequireAdvanced(IPluginStore store)
    {
        return store as IPluginStoreAdvanced
            ?? throw new BraintreeRefusalException(
                BraintreeFailureKind.StoreNotSupported,
                "Braintree: the plugin store cannot claim a key, which the plugin needs to charge a payment once.");
    }

    /// <summary>
    /// Refunds a payment once.
    /// </summary>
    /// <param name="gatewayOrderId">The reference of the payment.</param>
    /// <param name="transactionId">
    /// The Braintree id of the transaction the plugin reported when the payment was paid, or <see langword="null"/> or
    /// empty when the host holds none, which makes the transaction be searched for by the reference.
    /// </param>
    /// <param name="amountMinor">The amount to refund, in minor units.</param>
    /// <param name="refundId">The id the refund carries at Braintree.</param>
    /// <param name="alreadyRefundedMinor">What the host has recorded as refunded before this refund.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The Braintree id of the refund.</returns>
    /// <exception cref="BraintreeRefusalException">
    /// There is no transaction, it is not settled, its answer does not check out or the refund would pass what it was
    /// charged for.
    /// </exception>
    /// <exception cref="BraintreeApiException">Braintree refused the call or could not be reached.</exception>
    private async Task<string> RefundCoreAsync(
        string gatewayOrderId,
        string? transactionId,
        long amountMinor,
        string refundId,
        long alreadyRefundedMinor,
        CancellationToken ct)
    {
        RequireReference(gatewayOrderId);
        RequirePositiveAmount(amountMinor, nameof(amountMinor));
        var api = CreateClient();

        // The id the plugin reported is read directly, because a search by order id can lag; the check below that the
        // transaction carries the reference keeps a wrong id from refunding another payment.
        var transaction = await (string.IsNullOrEmpty(transactionId)
                ? api.FindTransactionAsync(gatewayOrderId, ct)
                : api.GetTransactionAsync(transactionId, ct))
            ?? throw new BraintreeRefusalException(
                BraintreeFailureKind.TransactionNotFound, "Braintree: the payment has no transaction to refund.");
        var currency = BraintreeCurrencies.FromAlpha(transaction.CurrencyCode);
        if (!transaction.IsFor(gatewayOrderId))
        {
            throw new BraintreeRefusalException(
                BraintreeFailureKind.AnswerForAnotherOrder,
                "Braintree: the transaction is not the one of the payment.");
        }

        if (string.IsNullOrEmpty(transaction.Id) || currency is null || transaction.AmountMinor is not { } charged)
        {
            throw new BraintreeRefusalException(
                BraintreeFailureKind.AmountUnreadable,
                "Braintree: the amount of the transaction cannot be read exactly.");
        }

        // A refund Braintree already holds under this id is the answer to a retry.
        var earlier = transaction.Refunds.FirstOrDefault(
            r => string.Equals(r.OrderId, refundId, StringComparison.Ordinal));
        if (earlier is not null)
        {
            return earlier.Id ?? throw new BraintreeApiException(
                BraintreeOperation.RefundTransaction, BraintreeFailureKind.UnreadableAnswer);
        }

        var refunded = 0L;
        foreach (var made in transaction.Refunds)
        {
            if (made.AmountMinor is not { } madeAmount)
            {
                throw new BraintreeRefusalException(
                    BraintreeFailureKind.AmountUnreadable,
                    "Braintree: the amount of an earlier refund cannot be read exactly.");
            }

            refunded += madeAmount;
        }

        var refundedBefore = Math.Max(refunded, alreadyRefundedMinor);
        var wholeCharge = refundedBefore == 0 && amountMinor == charged;
        if (wholeCharge && transaction.Status == BraintreeTransactionStatus.Voided)
        {
            // A reversal that reached Braintree before its answer was lost: the money is already back.
            return transaction.Id;
        }

        if (wholeCharge && BraintreeTransactionStatuses.IsReversible(transaction.Status))
        {
            // Nothing has settled, so the charge is voided in full; a part of it cannot be, and waits for settlement.
            return await api.ReverseAsync(transaction.Id, ct);
        }

        RequireRefundable(transaction, refundedBefore + amountMinor, charged);
        var refund = await api.RefundAsync(transaction.Id, amountMinor, currency, refundId, ct);
        if (string.IsNullOrEmpty(refund.Id) || !string.Equals(refund.OrderId, refundId, StringComparison.Ordinal))
        {
            _logger.LogWarning("Braintree did not confirm the refund it was asked for");
            throw new BraintreeApiException(
                BraintreeOperation.RefundTransaction, BraintreeFailureKind.RefundNotAccepted);
        }

        return refund.Id;
    }

    /// <summary>
    /// Refuses a refund that Braintree would not accept or that would pass what was charged.
    /// </summary>
    /// <param name="transaction">The transaction to refund.</param>
    /// <param name="refundedAfter">What would be refunded in total once this refund is made.</param>
    /// <param name="charged">What the transaction was charged for, in minor units.</param>
    /// <exception cref="BraintreeRefusalException">
    /// The transaction has not settled or the total passes the charge.
    /// </exception>
    private static void RequireRefundable(BraintreeTransaction transaction, long refundedAfter, long charged)
    {
        if (!BraintreeTransactionStatuses.IsRefundable(transaction.Status))
        {
            throw new BraintreeRefusalException(
                BraintreeFailureKind.TransactionNotSettled,
                "Braintree: the transaction has not settled yet, so it cannot be refunded. "
                + "Try again after settlement.");
        }

        if (refundedAfter > charged)
        {
            throw new BraintreeRefusalException(
                BraintreeFailureKind.RefundExceedsPayment,
                "Braintree: the refund would exceed what the transaction was charged for.");
        }
    }

    /// <summary>
    /// Builds the API client from the current settings.
    /// </summary>
    /// <returns>The client.</returns>
    /// <exception cref="BraintreeRefusalException">A setting is missing or unusable.</exception>
    private BraintreeApiClient CreateClient()
    {
        return new BraintreeApiClient(_http, ReadOptions(), _logger, _clock);
    }

    /// <summary>
    /// Reads the settings the API client needs.
    /// </summary>
    /// <returns>The options.</returns>
    /// <exception cref="BraintreeRefusalException">A setting is missing or unusable.</exception>
    private BraintreeClientOptions ReadOptions()
    {
        var mode = BraintreeModes.Read(GetConfig(BraintreeConfigKeys.Mode));
        return new BraintreeClientOptions(
            mode,
            RequiredSetting(BraintreeConfigKeys.PublicKey),
            RequiredSetting(BraintreeConfigKeys.PrivateKey),
            OptionalSetting(BraintreeConfigKeys.MerchantAccountId),
            OptionalSetting(BraintreeConfigKeys.DescriptorName));
    }

    /// <summary>
    /// Reads what the administrator turned on for the checkout page.
    /// </summary>
    /// <returns>The features; every one is off until its setting is <c>true</c>.</returns>
    private BraintreeCheckoutFeatures ReadFeatures()
    {
        return new BraintreeCheckoutFeatures(
            IsOn(BraintreeConfigKeys.ThreeDSecure),
            IsOn(BraintreeConfigKeys.PayPal),
            IsOn(BraintreeConfigKeys.GooglePay),
            OptionalSetting(BraintreeConfigKeys.GooglePayMerchantId),
            IsOn(BraintreeConfigKeys.DeviceData));
    }

    /// <summary>
    /// Reads a switch setting.
    /// </summary>
    /// <param name="key">The setting key.</param>
    /// <returns><see langword="true"/> only when the setting is the word <c>true</c>, in any letter case.</returns>
    private bool IsOn(string key)
    {
        return bool.TryParse(GetConfig(key), out var on) && on;
    }

    /// <summary>
    /// Reads a setting the plugin can work without.
    /// </summary>
    /// <param name="key">The setting key.</param>
    /// <returns>The value, or <see langword="null"/> while the setting is empty.</returns>
    private string? OptionalSetting(string key)
    {
        var value = GetConfig(key);
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    /// <summary>
    /// Reads a setting the plugin cannot work without.
    /// </summary>
    /// <param name="key">The setting key.</param>
    /// <returns>The value.</returns>
    /// <exception cref="BraintreeRefusalException">The setting is empty.</exception>
    private string RequiredSetting(string key)
    {
        var value = GetConfig(key);
        return string.IsNullOrWhiteSpace(value)
            ? throw new BraintreeRefusalException(
                BraintreeFailureKind.SettingMissing, $"Braintree: the '{key}' setting is empty.")
            : value;
    }

    /// <summary>
    /// Reads the currency setting.
    /// </summary>
    /// <returns>The configured currency, or the default one while none is set.</returns>
    /// <exception cref="BraintreeRefusalException">
    /// The setting names a currency the plugin does not charge in.
    /// </exception>
    private BraintreeCurrency ConfiguredCurrency()
    {
        var configured = GetConfig(BraintreeConfigKeys.Currency);
        var alpha = string.IsNullOrWhiteSpace(configured) ? DefaultCurrency : configured;
        return BraintreeCurrencies.FromAlpha(alpha)
            ?? throw new BraintreeRefusalException(
                BraintreeFailureKind.UnsupportedCurrency,
                $"Braintree: the '{BraintreeConfigKeys.Currency}' setting names a currency the plugin does not offer.");
    }
}
