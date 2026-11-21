using Innovayse.Hostpanel.Plugins.Braintree.Domain;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// The shared text cut: to a length, and never through the middle of a surrogate pair.
/// </summary>
public sealed class BraintreeTextTests
{
    /// <summary>
    /// A text within the limit is returned as it is.
    /// </summary>
    [Fact]
    public void Truncate_TextWithinTheLimit_IsUnchanged()
    {
        Assert.Equal("abc", BraintreeText.Truncate("abc", 3));
    }

    /// <summary>
    /// A longer text is cut to the limit.
    /// </summary>
    [Fact]
    public void Truncate_LongerText_IsCutToTheLimit()
    {
        Assert.Equal("ab", BraintreeText.Truncate("abc", 2));
    }

    /// <summary>
    /// A cut that would fall between the two halves of a pair drops the pair whole.
    /// </summary>
    [Fact]
    public void Truncate_CutInsideASurrogatePair_DropsTheWholePair()
    {
        Assert.Equal("a", BraintreeText.Truncate("a\U0001F600b", 2));
    }

    /// <summary>
    /// A cut right after a complete pair keeps it.
    /// </summary>
    [Fact]
    public void Truncate_CutAfterASurrogatePair_KeepsIt()
    {
        Assert.Equal("a\U0001F600", BraintreeText.Truncate("a\U0001F600b", 3));
    }
}
