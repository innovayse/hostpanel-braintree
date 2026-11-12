namespace Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;

/// <summary>
/// The error classes the Braintree GraphQL API documents for an error entry, plus one for every other word. Values
/// start at 1.
/// </summary>
internal enum BraintreeErrorClass
{
    /// <summary>
    /// The credentials were not accepted.
    /// </summary>
    Authentication = 1,

    /// <summary>
    /// The credentials are valid but may not do this.
    /// </summary>
    Authorization = 2,

    /// <summary>
    /// Braintree failed on its side.
    /// </summary>
    Internal = 3,

    /// <summary>
    /// The thing asked about does not exist.
    /// </summary>
    NotFound = 4,

    /// <summary>
    /// The operation is not implemented.
    /// </summary>
    NotImplemented = 5,

    /// <summary>
    /// Too many calls were made.
    /// </summary>
    ResourceLimit = 6,

    /// <summary>
    /// Braintree is temporarily unavailable.
    /// </summary>
    ServiceAvailability = 7,

    /// <summary>
    /// The client is not supported.
    /// </summary>
    UnsupportedClient = 8,

    /// <summary>
    /// The input was refused by a validation rule.
    /// </summary>
    Validation = 9,

    /// <summary>
    /// A word that is not exactly one of the documented ones.
    /// </summary>
    Unknown = 10,
}
