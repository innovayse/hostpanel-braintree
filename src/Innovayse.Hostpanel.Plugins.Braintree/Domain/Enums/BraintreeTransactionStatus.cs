namespace Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;

/// <summary>
/// The statuses of a Braintree transaction that the plugin knows by name, plus one for every other word. Values start
/// at 1 and are written explicitly, so reordering the list can never change one.
/// </summary>
internal enum BraintreeTransactionStatus
{
    /// <summary>
    /// The authorization succeeded and the money is held but not captured.
    /// </summary>
    Authorized = 1,

    /// <summary>
    /// The authorization is still being processed.
    /// </summary>
    Authorizing = 2,

    /// <summary>
    /// The authorization ran out before it was captured.
    /// </summary>
    AuthorizationExpired = 3,

    /// <summary>
    /// The transaction failed.
    /// </summary>
    Failed = 4,

    /// <summary>
    /// Braintree rejected the transaction, for example on a fraud or a card verification rule.
    /// </summary>
    GatewayRejected = 5,

    /// <summary>
    /// The card issuer declined the transaction.
    /// </summary>
    ProcessorDeclined = 6,

    /// <summary>
    /// The money has reached the merchant.
    /// </summary>
    Settled = 7,

    /// <summary>
    /// The settlement of a method that confirms later has been confirmed.
    /// </summary>
    SettlementConfirmed = 8,

    /// <summary>
    /// The settlement was declined after the transaction was submitted.
    /// </summary>
    SettlementDeclined = 9,

    /// <summary>
    /// The settlement of a method that confirms later is pending.
    /// </summary>
    SettlementPending = 10,

    /// <summary>
    /// The transaction is settling.
    /// </summary>
    Settling = 11,

    /// <summary>
    /// The transaction was captured and waits for the next settlement batch.
    /// </summary>
    SubmittedForSettlement = 12,

    /// <summary>
    /// The transaction was voided before it settled.
    /// </summary>
    Voided = 13,

    /// <summary>
    /// A word that is not exactly one of the documented ones.
    /// </summary>
    Unknown = 14,
}
