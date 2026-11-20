namespace Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;

/// <summary>
/// Why a call or a request was refused, carried by the exceptions of this plugin so that a caller and a test can tell
/// the cases apart without reading a message. Values start at 1.
/// </summary>
internal enum BraintreeFailureKind
{
    /// <summary>
    /// A setting the plugin needs is empty.
    /// </summary>
    SettingMissing = 1,

    /// <summary>
    /// A setting holds something that cannot be used, such as a key that cannot be sent or an unknown mode.
    /// </summary>
    SettingInvalid = 2,

    /// <summary>
    /// The currency is not one this plugin charges in.
    /// </summary>
    UnsupportedCurrency = 3,

    /// <summary>
    /// An answer names another order than the one that was asked about.
    /// </summary>
    AnswerForAnotherOrder = 4,

    /// <summary>
    /// Braintree has no transaction for the order, so there is nothing to refund.
    /// </summary>
    TransactionNotFound = 5,

    /// <summary>
    /// The transaction has not settled, so it cannot be refunded yet.
    /// </summary>
    TransactionNotSettled = 6,

    /// <summary>
    /// A refund would pass what the transaction was charged for.
    /// </summary>
    RefundExceedsPayment = 7,

    /// <summary>
    /// An amount in an answer cannot be read exactly.
    /// </summary>
    AmountUnreadable = 8,

    /// <summary>
    /// More than one transaction carries the order id, so none of them can be trusted to be the payment.
    /// </summary>
    AmbiguousTransactions = 9,

    /// <summary>
    /// Braintree did not accept the refund.
    /// </summary>
    RefundNotAccepted = 10,

    /// <summary>
    /// Braintree answered a client token request with no usable token.
    /// </summary>
    ClientTokenNotUsable = 11,

    /// <summary>
    /// The call timed out.
    /// </summary>
    Timeout = 12,

    /// <summary>
    /// The connection to Braintree failed.
    /// </summary>
    ConnectionFailed = 13,

    /// <summary>
    /// Braintree answered with a failure status other than a rate limit or a server failure.
    /// </summary>
    HttpStatus = 14,

    /// <summary>
    /// A success answer was unreadable, too large or not the JSON the call promises.
    /// </summary>
    UnreadableAnswer = 15,

    /// <summary>
    /// The answer came from another host than the one that was called.
    /// </summary>
    RedirectedAway = 16,

    /// <summary>
    /// Braintree did not accept the credentials.
    /// </summary>
    Unauthenticated = 17,

    /// <summary>
    /// The credentials are valid but may not do this.
    /// </summary>
    Forbidden = 18,

    /// <summary>
    /// Braintree does not know the thing the call named.
    /// </summary>
    NotFound = 19,

    /// <summary>
    /// A validation rule of Braintree refused the input.
    /// </summary>
    Rejected = 20,

    /// <summary>
    /// Braintree answered that too many calls were made, so the call can be repeated later.
    /// </summary>
    RateLimited = 21,

    /// <summary>
    /// Braintree failed or is unavailable, so the call can be repeated later.
    /// </summary>
    ServerError = 22,

    /// <summary>
    /// Braintree does not support the operation or the client.
    /// </summary>
    NotSupported = 23,

    /// <summary>
    /// Braintree reported an error of a class its documentation does not list, so the outcome is unknown.
    /// </summary>
    UnknownError = 24,

    /// <summary>
    /// The store the host gave the plugin cannot make the claim that keeps two charges of one payment apart.
    /// </summary>
    StoreNotSupported = 25,

    /// <summary>
    /// A refund was asked for without the refund id that makes it safe to repeat.
    /// </summary>
    RefundIdRequired = 26,

    /// <summary>
    /// Braintree did not accept the reversal of a transaction that has not settled.
    /// </summary>
    ReversalNotAccepted = 27,
}
