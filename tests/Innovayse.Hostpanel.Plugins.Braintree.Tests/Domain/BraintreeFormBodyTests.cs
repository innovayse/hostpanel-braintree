using System.Text;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// Reading the form body a webhook is posted in.
/// </summary>
public sealed class BraintreeFormBodyTests
{
    /// <summary>
    /// Fields are decoded, a plus is a space, and a repeated name keeps its first value.
    /// </summary>
    [Fact]
    public void Parse_Form_DecodesFieldsAndKeepsTheFirstValue()
    {
        var fields = BraintreeFormBody.Parse(Encoding.UTF8.GetBytes("a=1%2B2&b=x+y&a=other"));

        Assert.NotNull(fields);
        Assert.Equal("1+2", fields!["a"]);
        Assert.Equal("x y", fields["b"]);
    }

    /// <summary>
    /// A body that is not UTF-8, or that has more fields than a webhook ever sends, is unreadable.
    /// </summary>
    [Fact]
    public void Parse_UnreadableBody_IsNull()
    {
        Assert.Null(BraintreeFormBody.Parse(new byte[] { 0xC3, 0x28 }));
        Assert.Null(BraintreeFormBody.Parse(Encoding.UTF8.GetBytes(string.Join("&", Enumerable.Repeat("a=1", 17)))));
    }

    /// <summary>
    /// The form media type is recognised with parameters and in any letter case; anything else is not a form.
    /// </summary>
    [Theory]
    [InlineData("application/x-www-form-urlencoded", true)]
    [InlineData("Application/X-WWW-Form-Urlencoded; charset=utf-8", true)]
    [InlineData("application/json", false)]
    [InlineData(null, false)]
    public void IsForm_MediaType_IsRecognised(string? contentType, bool expected)
    {
        Assert.Equal(expected, BraintreeFormBody.IsForm(contentType));
    }
}
