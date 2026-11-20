using Innovayse.Hostpanel.Plugins.Braintree.Domain;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// The device data a payer's browser brings back: only a plain, bounded text is passed on.
/// </summary>
public sealed class BraintreeDeviceDataTests
{
    /// <summary>
    /// A text with no control character, up to the limit, can be device data.
    /// </summary>
    /// <param name="value">The text.</param>
    [Theory]
    [InlineData("{\"device_session_id\":\"abc\",\"fraud_merchant_id\":\"600000\"}")]
    [InlineData("x")]
    public void IsWellFormed_APlainText_IsAccepted(string value)
    {
        Assert.True(BraintreeDeviceData.IsWellFormed(value));
    }

    /// <summary>
    /// A text at the limit is accepted and one past it is not.
    /// </summary>
    [Fact]
    public void IsWellFormed_TheLimit_IsInclusive()
    {
        Assert.True(BraintreeDeviceData.IsWellFormed(new string('a', BraintreeDeviceData.MaxLength)));
        Assert.False(BraintreeDeviceData.IsWellFormed(new string('a', BraintreeDeviceData.MaxLength + 1)));
    }

    /// <summary>
    /// A missing, empty or control character text is not device data.
    /// </summary>
    /// <param name="value">The text.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("a\nb")]
    [InlineData("a\u0000b")]
    public void IsWellFormed_MissingEmptyOrWithAControlCharacter_IsRefused(string? value)
    {
        Assert.False(BraintreeDeviceData.IsWellFormed(value));
    }
}
