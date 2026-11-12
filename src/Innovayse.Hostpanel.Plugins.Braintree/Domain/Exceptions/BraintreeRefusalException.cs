using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Braintree.Domain.Exceptions;

/// <summary>
/// The plugin refused to act, before a call or because of what an answer said: a setting is missing or unusable, an
/// answer is for another order, a refund is not allowed. It derives from <see cref="InvalidOperationException"/> so the
/// host reads it as a failed operation, and carries the kind so that a caller and a test do not read a message. The
/// message never holds a key, a nonce, a reference or a response body.
/// </summary>
internal sealed class BraintreeRefusalException : InvalidOperationException
{
    /// <summary>
    /// Initializes the exception.
    /// </summary>
    /// <param name="kind">Why the plugin refused.</param>
    /// <param name="message">A sentence that names the setting or the rule, and nothing secret.</param>
    public BraintreeRefusalException(BraintreeFailureKind kind, string message)
        : base(message)
    {
        Kind = kind;
    }

    /// <summary>
    /// Gets why the plugin refused.
    /// </summary>
    public BraintreeFailureKind Kind { get; }
}
