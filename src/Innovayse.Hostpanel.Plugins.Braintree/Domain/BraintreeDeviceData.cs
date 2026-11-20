namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// The device data Drop-in collects for the fraud tools and the browser brings back next to the nonce. It comes from
/// the payer, so it is untrusted: it is only ever sent to Braintree as a variable of the charge, never believed, and
/// a value of an unexpected shape is dropped, so a charge never fails on it.
/// </summary>
internal static class BraintreeDeviceData
{
    /// <summary>
    /// The name of the return parameter that carries the device data.
    /// </summary>
    public const string ParameterName = "device_data";

    /// <summary>
    /// The most characters accepted, well under the host's limit on a return parameter.
    /// </summary>
    public const int MaxLength = 1000;

    /// <summary>
    /// Tells whether a text can be device data.
    /// </summary>
    /// <param name="value">The text; may be <see langword="null"/>.</param>
    /// <returns>
    /// <see langword="true"/> for 1 to <see cref="MaxLength"/> characters with no control character.
    /// </returns>
    public static bool IsWellFormed(string? value)
    {
        return value is { Length: > 0 and <= MaxLength } && !value.Any(char.IsControl);
    }
}
