using Innovayse.Hostpanel.Plugins.Braintree.Domain;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// The reference of a payment and the id of a refund.
/// </summary>
public sealed class BraintreeOrderReferencesTests
{
    /// <summary>
    /// A well formed suffix used by the tests.
    /// </summary>
    private const string Suffix = "AbCdEfGhIjKlMnOpQrSt-_";

    /// <summary>
    /// A fresh suffix has the documented length and is made of token characters only.
    /// </summary>
    [Fact]
    public void NewSuffix_EveryCall_IsWellFormedAndDifferent()
    {
        var first = BraintreeOrderReferences.NewSuffix();
        var second = BraintreeOrderReferences.NewSuffix();

        Assert.Equal(BraintreeOrderReferences.SuffixLength, first.Length);
        Assert.Matches("^[A-Za-z0-9_-]+$", first);
        Assert.NotEqual(first, second);
    }

    /// <summary>
    /// A reference is the order number, a dot and the suffix, and it is valid.
    /// </summary>
    [Fact]
    public void Create_OrderNumber_BuildsAValidReference()
    {
        var reference = BraintreeOrderReferences.Create("INV-1001", Suffix);

        Assert.Equal("INV-1001." + Suffix, reference);
        Assert.True(BraintreeOrderReferences.IsValid(reference));
    }

    /// <summary>
    /// A character a reference may not carry becomes a hyphen, and a long number is cut.
    /// </summary>
    [Fact]
    public void Create_AwkwardOrderNumber_IsMadeSafeAndCut()
    {
        var odd = BraintreeOrderReferences.Create("INV/2026 #7", Suffix);
        var cut = BraintreeOrderReferences.Create(new string('a', 200), Suffix);

        Assert.Equal("INV-2026--7." + Suffix, odd);
        Assert.Equal(BraintreeOrderReferences.MaxOrderNumberLength + 1 + Suffix.Length, cut.Length);
        Assert.True(BraintreeOrderReferences.IsValid(cut));
    }

    /// <summary>
    /// An empty order number and a malformed suffix are refused.
    /// </summary>
    [Fact]
    public void Create_EmptyNumberOrBadSuffix_Throws()
    {
        Assert.Throws<ArgumentException>(() => BraintreeOrderReferences.Create(" ", Suffix));
        Assert.Throws<ArgumentException>(() => BraintreeOrderReferences.Create("INV-1", "short"));
        Assert.Throws<ArgumentException>(() => BraintreeOrderReferences.Create("INV-1", "AbCdEfGhIjKlMnOpQrSt.!"));
    }

    /// <summary>
    /// Only the exact shape is a reference.
    /// </summary>
    /// <param name="text">The text.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("INV-1001")]
    [InlineData(".AbCdEfGhIjKlMnOpQrSt-_")]
    [InlineData("INV-1001.AbCdEfGhIjKlMnOpQrSt-")]
    [InlineData("INV-1001.AbCdEfGhIjKlMnOpQrSt-_x")]
    [InlineData("INV 1001.AbCdEfGhIjKlMnOpQrSt-_")]
    [InlineData("INV-1001.AbCdEfGhIjKlMnOpQrS.-_")]
    public void IsValid_NotTheShape_IsRefused(string? text)
    {
        Assert.False(BraintreeOrderReferences.IsValid(text));
    }

    /// <summary>
    /// A refund id is accepted only as it is: letters, digits, hyphen, underscore, dot and colon.
    /// </summary>
    /// <param name="refundId">The id.</param>
    /// <param name="expected">Whether it can be kept.</param>
    [Theory]
    [InlineData("0b6f1c1e-6a4d-4c43-9d53-0a1c7d2e9f10", true)]
    [InlineData("refund:1.2_3", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("a b", false)]
    [InlineData("a/b", false)]
    public void IsValidRefundId_Id_IsRefusedNotChanged(string? refundId, bool expected)
    {
        Assert.Equal(expected, BraintreeOrderReferences.IsValidRefundId(refundId));
    }

    /// <summary>
    /// A refund id over the limit is refused.
    /// </summary>
    [Fact]
    public void IsValidRefundId_TooLong_IsRefused()
    {
        var limit = BraintreeOrderReferences.MaxRefundIdLength;

        Assert.True(BraintreeOrderReferences.IsValidRefundId(new string('a', limit)));
        Assert.False(BraintreeOrderReferences.IsValidRefundId(new string('a', limit + 1)));
    }
}
