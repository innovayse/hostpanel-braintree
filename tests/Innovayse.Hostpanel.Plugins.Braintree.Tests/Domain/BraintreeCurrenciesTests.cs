using Innovayse.Hostpanel.Plugins.Braintree.Domain;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// The currency table.
/// </summary>
public sealed class BraintreeCurrenciesTests
{
    /// <summary>
    /// A listed currency is found by its exact code.
    /// </summary>
    [Fact]
    public void FromAlpha_ListedCode_FindsTheCurrency()
    {
        var currency = BraintreeCurrencies.FromAlpha("USD");

        Assert.Equal("840", currency?.Numeric);
        Assert.Equal(2, currency?.Exponent);
    }

    /// <summary>
    /// A code in another case, an unknown code and a missing one find nothing.
    /// </summary>
    /// <param name="alpha">The code.</param>
    [Theory]
    [InlineData("usd")]
    [InlineData("XXX")]
    [InlineData("")]
    [InlineData(null)]
    public void FromAlpha_NotListed_FindsNothing(string? alpha)
    {
        Assert.Null(BraintreeCurrencies.FromAlpha(alpha));
    }

    /// <summary>
    /// Every code and number in the table is unique and well formed.
    /// </summary>
    [Fact]
    public void All_TheTable_HasUniqueWellFormedCodes()
    {
        var all = BraintreeCurrencies.All;

        Assert.Equal(all.Count, all.Select(c => c.Alpha).Distinct().Count());
        Assert.Equal(all.Count, all.Select(c => c.Numeric).Distinct().Count());
        Assert.All(all, c => Assert.Matches("^[A-Z]{3}$", c.Alpha));
        Assert.All(all, c => Assert.Matches("^[0-9]{3}$", c.Numeric));
        Assert.All(all, c => Assert.InRange(c.Exponent, 0, 2));
    }
}
