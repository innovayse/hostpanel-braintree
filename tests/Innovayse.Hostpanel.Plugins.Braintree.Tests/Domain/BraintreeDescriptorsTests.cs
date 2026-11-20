using Innovayse.Hostpanel.Plugins.Braintree.Domain;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// The statement descriptor name: a company part, one star and a product part, in 22 characters at most.
/// </summary>
public sealed class BraintreeDescriptorsTests
{
    /// <summary>
    /// A name with one inner star, in printable ASCII and within the limit, is accepted.
    /// </summary>
    /// <param name="value">The name.</param>
    [Theory]
    [InlineData("ACME*HOSTING")]
    [InlineData("A*B")]
    [InlineData("COMPANYNAME*PRODUCTNAM")]
    public void IsWellFormedName_CompanyStarProduct_IsAccepted(string value)
    {
        Assert.True(BraintreeDescriptors.IsWellFormedName(value));
    }

    /// <summary>
    /// A name that is missing, too short or too long, has no star or more than one, a star at an end, or a character
    /// outside printable ASCII, is refused.
    /// </summary>
    /// <param name="value">The name.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("A*")]
    [InlineData("ACME")]
    [InlineData("*ACME")]
    [InlineData("ACME*")]
    [InlineData("AC*ME*HOSTING")]
    [InlineData("COMPANYNAME*PRODUCTNAME1")]
    [InlineData("ACME*HOSTÉ")]
    [InlineData("ACME*HOST\tING")]
    public void IsWellFormedName_AnythingElse_IsRefused(string? value)
    {
        Assert.False(BraintreeDescriptors.IsWellFormedName(value));
    }
}
