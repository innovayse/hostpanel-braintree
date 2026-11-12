using Innovayse.Hostpanel.Plugins.Braintree.Domain;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// The check of an error code before it is kept or acted on.
/// </summary>
public sealed class BraintreeErrorCodesTests
{
    /// <summary>
    /// A short token is kept as it is.
    /// </summary>
    [Fact]
    public void Read_ShortToken_IsKept()
    {
        Assert.Equal("91564", BraintreeErrorCodes.Read("91564"));
    }

    /// <summary>
    /// A code that is missing, too long, or holds anything but token characters is dropped.
    /// </summary>
    /// <param name="raw">The code.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12345678901234567")]
    [InlineData("91 564")]
    [InlineData("91564\n")]
    [InlineData("<script>")]
    public void Read_NotAToken_IsDropped(string? raw)
    {
        Assert.Null(BraintreeErrorCodes.Read(raw));
    }

    /// <summary>
    /// Only the two documented nonce codes are a refusal of the payer's payment method.
    /// </summary>
    /// <param name="code">The code.</param>
    /// <param name="expected">Whether it is a nonce refusal.</param>
    [Theory]
    [InlineData("91564", true)]
    [InlineData("91565", true)]
    [InlineData("91566", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsNonceRefusal_Code_IsOnlyTheDocumentedTwo(string? code, bool expected)
    {
        Assert.Equal(expected, BraintreeErrorCodes.IsNonceRefusal(code));
    }
}
