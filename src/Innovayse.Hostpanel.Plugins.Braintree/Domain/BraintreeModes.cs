using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// Reads the mode setting. An empty one means the sandbox, so a half configured plugin moves no real money, and a word
/// that is not exactly one of the two is refused rather than guessed.
/// </summary>
internal static class BraintreeModes
{
    /// <summary>
    /// The setting word of the sandbox.
    /// </summary>
    public const string SandboxWord = "sandbox";

    /// <summary>
    /// The setting word of the production environment.
    /// </summary>
    public const string LiveWord = "live";

    /// <summary>
    /// Reads the mode setting.
    /// </summary>
    /// <param name="raw">The setting; may be <see langword="null"/> or empty.</param>
    /// <returns>The mode.</returns>
    /// <exception cref="BraintreeRefusalException">The setting holds something other than the two words.</exception>
    public static BraintreeMode Read(string? raw)
    {
        return raw switch
        {
            null or "" or SandboxWord => BraintreeMode.Sandbox,
            LiveWord => BraintreeMode.Live,
            _ => throw new BraintreeRefusalException(
                BraintreeFailureKind.SettingInvalid,
                $"Braintree: the mode setting must be '{SandboxWord}' or '{LiveWord}'."),
        };
    }
}
