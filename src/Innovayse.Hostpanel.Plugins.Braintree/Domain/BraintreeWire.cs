using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// The words Braintree writes on the wire, spelled out one by one. Nothing is derived from an enum name, so an edit of
/// an enum can never change a word read or reported, and a word that is not exactly one of the documented ones reads
/// as unknown, whatever its case and however it is separated.
/// </summary>
internal static class BraintreeWire
{
    /// <summary>
    /// The word the host is given for a status the plugin does not know. It is the plugin's own word, not Braintree's.
    /// </summary>
    public const string UnknownWord = "unknown";

    /// <summary>
    /// The word the host is given while no transaction exists for a payment yet. It is the plugin's own word.
    /// </summary>
    public const string NotChargedWord = "notCharged";

    /// <summary>
    /// The word the host is given when Braintree refused the payment method nonce. It is the plugin's own word.
    /// </summary>
    public const string NonceRefusedWord = "nonceRefused";

    /// <summary>
    /// The status word of an authorized transaction.
    /// </summary>
    private const string AuthorizedWord = "AUTHORIZED";

    /// <summary>
    /// The status word of a transaction that is being authorized.
    /// </summary>
    private const string AuthorizingWord = "AUTHORIZING";

    /// <summary>
    /// The status word of an authorization that ran out.
    /// </summary>
    private const string AuthorizationExpiredWord = "AUTHORIZATION_EXPIRED";

    /// <summary>
    /// The status word of a failed transaction.
    /// </summary>
    private const string FailedWord = "FAILED";

    /// <summary>
    /// The status word of a transaction Braintree rejected.
    /// </summary>
    private const string GatewayRejectedWord = "GATEWAY_REJECTED";

    /// <summary>
    /// The status word of a transaction the issuer declined.
    /// </summary>
    private const string ProcessorDeclinedWord = "PROCESSOR_DECLINED";

    /// <summary>
    /// The status word of a settled transaction.
    /// </summary>
    private const string SettledWord = "SETTLED";

    /// <summary>
    /// The status word of a transaction whose settlement was confirmed.
    /// </summary>
    private const string SettlementConfirmedWord = "SETTLEMENT_CONFIRMED";

    /// <summary>
    /// The status word of a transaction whose settlement was declined.
    /// </summary>
    private const string SettlementDeclinedWord = "SETTLEMENT_DECLINED";

    /// <summary>
    /// The status word of a transaction whose settlement is pending.
    /// </summary>
    private const string SettlementPendingWord = "SETTLEMENT_PENDING";

    /// <summary>
    /// The status word of a transaction that is settling.
    /// </summary>
    private const string SettlingWord = "SETTLING";

    /// <summary>
    /// The status word of a captured transaction that waits for settlement.
    /// </summary>
    private const string SubmittedForSettlementWord = "SUBMITTED_FOR_SETTLEMENT";

    /// <summary>
    /// The status word of a voided transaction.
    /// </summary>
    private const string VoidedWord = "VOIDED";

    /// <summary>
    /// The error class word of refused credentials.
    /// </summary>
    private const string AuthenticationWord = "AUTHENTICATION";

    /// <summary>
    /// The error class word of credentials that may not do the operation.
    /// </summary>
    private const string AuthorizationWord = "AUTHORIZATION";

    /// <summary>
    /// The error class word of a failure on Braintree's side.
    /// </summary>
    private const string InternalWord = "INTERNAL";

    /// <summary>
    /// The error class word of something that does not exist.
    /// </summary>
    private const string NotFoundWord = "NOT_FOUND";

    /// <summary>
    /// The error class word of an operation that is not implemented.
    /// </summary>
    private const string NotImplementedWord = "NOT_IMPLEMENTED";

    /// <summary>
    /// The error class word of too many calls.
    /// </summary>
    private const string ResourceLimitWord = "RESOURCE_LIMIT";

    /// <summary>
    /// The error class word of a service that is temporarily unavailable.
    /// </summary>
    private const string ServiceAvailabilityWord = "SERVICE_AVAILABILITY";

    /// <summary>
    /// The error class word of a client that is not supported.
    /// </summary>
    private const string UnsupportedClientWord = "UNSUPPORTED_CLIENT";

    /// <summary>
    /// The error class word of input a validation rule refused.
    /// </summary>
    private const string ValidationWord = "VALIDATION";

    /// <summary>
    /// Reads the status word of a transaction.
    /// </summary>
    /// <param name="raw">The word as Braintree sent it; may be <see langword="null"/>.</param>
    /// <returns>The status, or unknown for a word that is not exactly a documented one.</returns>
    public static BraintreeTransactionStatus ReadTransactionStatus(string? raw)
    {
        return raw switch
        {
            AuthorizedWord => BraintreeTransactionStatus.Authorized,
            AuthorizingWord => BraintreeTransactionStatus.Authorizing,
            AuthorizationExpiredWord => BraintreeTransactionStatus.AuthorizationExpired,
            FailedWord => BraintreeTransactionStatus.Failed,
            GatewayRejectedWord => BraintreeTransactionStatus.GatewayRejected,
            ProcessorDeclinedWord => BraintreeTransactionStatus.ProcessorDeclined,
            SettledWord => BraintreeTransactionStatus.Settled,
            SettlementConfirmedWord => BraintreeTransactionStatus.SettlementConfirmed,
            SettlementDeclinedWord => BraintreeTransactionStatus.SettlementDeclined,
            SettlementPendingWord => BraintreeTransactionStatus.SettlementPending,
            SettlingWord => BraintreeTransactionStatus.Settling,
            SubmittedForSettlementWord => BraintreeTransactionStatus.SubmittedForSettlement,
            VoidedWord => BraintreeTransactionStatus.Voided,
            _ => BraintreeTransactionStatus.Unknown,
        };
    }

    /// <summary>
    /// Gets the word a status is reported to the host with: the documented word of a status the plugin knows, and
    /// <see cref="UnknownWord"/> for any other, so a word Braintree sends that is not documented never reaches the
    /// host.
    /// </summary>
    /// <param name="status">The status read with <see cref="ReadTransactionStatus"/>.</param>
    /// <returns>The word.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="status"/> is not a defined status.</exception>
    public static string WordOf(BraintreeTransactionStatus status)
    {
        return status switch
        {
            BraintreeTransactionStatus.Authorized => AuthorizedWord,
            BraintreeTransactionStatus.Authorizing => AuthorizingWord,
            BraintreeTransactionStatus.AuthorizationExpired => AuthorizationExpiredWord,
            BraintreeTransactionStatus.Failed => FailedWord,
            BraintreeTransactionStatus.GatewayRejected => GatewayRejectedWord,
            BraintreeTransactionStatus.ProcessorDeclined => ProcessorDeclinedWord,
            BraintreeTransactionStatus.Settled => SettledWord,
            BraintreeTransactionStatus.SettlementConfirmed => SettlementConfirmedWord,
            BraintreeTransactionStatus.SettlementDeclined => SettlementDeclinedWord,
            BraintreeTransactionStatus.SettlementPending => SettlementPendingWord,
            BraintreeTransactionStatus.Settling => SettlingWord,
            BraintreeTransactionStatus.SubmittedForSettlement => SubmittedForSettlementWord,
            BraintreeTransactionStatus.Voided => VoidedWord,
            BraintreeTransactionStatus.Unknown => UnknownWord,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown Braintree status."),
        };
    }

    /// <summary>
    /// Reads the error class word of an error entry.
    /// </summary>
    /// <param name="raw">The word as Braintree sent it; may be <see langword="null"/>.</param>
    /// <returns>The class, or unknown for a word that is not exactly a documented one.</returns>
    public static BraintreeErrorClass ReadErrorClass(string? raw)
    {
        return raw switch
        {
            AuthenticationWord => BraintreeErrorClass.Authentication,
            AuthorizationWord => BraintreeErrorClass.Authorization,
            InternalWord => BraintreeErrorClass.Internal,
            NotFoundWord => BraintreeErrorClass.NotFound,
            NotImplementedWord => BraintreeErrorClass.NotImplemented,
            ResourceLimitWord => BraintreeErrorClass.ResourceLimit,
            ServiceAvailabilityWord => BraintreeErrorClass.ServiceAvailability,
            UnsupportedClientWord => BraintreeErrorClass.UnsupportedClient,
            ValidationWord => BraintreeErrorClass.Validation,
            _ => BraintreeErrorClass.Unknown,
        };
    }
}
