using Innovayse.Hostpanel.Plugins.Braintree.Domain;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// The conversion between minor units and the decimal text Braintree writes.
/// </summary>
public sealed class BraintreeAmountsTests
{
    /// <summary>
    /// A currency with two decimals.
    /// </summary>
    private static readonly BraintreeCurrency Dollar = new("USD", "840", 2);

    /// <summary>
    /// A currency with no decimals.
    /// </summary>
    private static readonly BraintreeCurrency Yen = new("JPY", "392", 0);

    /// <summary>
    /// An amount is written with exactly the currency's number of decimals.
    /// </summary>
    /// <param name="minor">The amount in minor units.</param>
    /// <param name="expected">The text Braintree reads.</param>
    [Theory]
    [InlineData(0, "0.00")]
    [InlineData(5, "0.05")]
    [InlineData(1050, "10.50")]
    [InlineData(123456789, "1234567.89")]
    public void ToText_TwoDecimals_WritesExactlyTwo(long minor, string expected)
    {
        Assert.Equal(expected, BraintreeAmounts.ToText(minor, Dollar));
    }

    /// <summary>
    /// A currency with no decimals is written as a whole number.
    /// </summary>
    [Fact]
    public void ToText_NoDecimals_WritesAWholeNumber()
    {
        Assert.Equal("1500", BraintreeAmounts.ToText(1500, Yen));
    }

    /// <summary>
    /// A negative amount is refused.
    /// </summary>
    [Fact]
    public void ToText_NegativeAmount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BraintreeAmounts.ToText(-1, Dollar));
    }

    /// <summary>
    /// A text that fits the currency reads back to the minor units it was written from.
    /// </summary>
    /// <param name="text">The decimal text.</param>
    /// <param name="expected">The minor units.</param>
    [Theory]
    [InlineData("10.50", 1050)]
    [InlineData("10.5", 1050)]
    [InlineData("10", 1000)]
    [InlineData("0.05", 5)]
    public void TryParseMinor_ExactText_ReadsMinorUnits(string text, long expected)
    {
        Assert.Equal(expected, BraintreeAmounts.TryParseMinor(text, Dollar));
    }

    /// <summary>
    /// Anything that is not plain digits with at most the currency's decimals is not an amount.
    /// </summary>
    /// <param name="text">The text.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(".5")]
    [InlineData("10.")]
    [InlineData("10.505")]
    [InlineData("-1.00")]
    [InlineData("1,50")]
    [InlineData("1e3")]
    [InlineData(" 1.00")]
    [InlineData("1.0.0")]
    [InlineData("99999999999999999999")]
    public void TryParseMinor_NotExact_ReadsNothing(string? text)
    {
        Assert.Null(BraintreeAmounts.TryParseMinor(text, Dollar));
    }

    /// <summary>
    /// A currency with no decimals accepts a whole number only.
    /// </summary>
    [Fact]
    public void TryParseMinor_NoDecimals_RefusesAFraction()
    {
        Assert.Equal(1500, BraintreeAmounts.TryParseMinor("1500", Yen));
        Assert.Null(BraintreeAmounts.TryParseMinor("1500.00", Yen));
    }
}
