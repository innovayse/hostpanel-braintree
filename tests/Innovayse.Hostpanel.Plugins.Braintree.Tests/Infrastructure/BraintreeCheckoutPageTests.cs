using System.Text;
using Innovayse.Hostpanel.Plugins.Braintree.Application;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Infrastructure;

/// <summary>
/// The checkout page: a fixed script, encoded attributes, and texts in the three languages.
/// </summary>
public sealed class BraintreeCheckoutPageTests
{
    /// <summary>
    /// Renders the page for a view.
    /// </summary>
    /// <param name="token">The client token.</param>
    /// <param name="returnUrl">The return address.</param>
    /// <param name="language">The language.</param>
    /// <returns>The page text.</returns>
    private static string Render(
        string token = "tok", string returnUrl = "https://panel.example.com/r", string language = "en")
    {
        var view = new BraintreeCheckoutView(token, returnUrl, language);
        return Encoding.UTF8.GetString(new BraintreeCheckoutPage().Render(view));
    }

    /// <summary>
    /// The page loads the pinned Drop-in script and names the nonce parameter in an attribute.
    /// </summary>
    [Fact]
    public void Render_ThePage_LoadsDropInAndNamesTheNonceParameter()
    {
        var page = Render();

        Assert.Contains(
            "<script src=\"" + BraintreeCheckoutPage.DropInScriptUrl + "\"></script>", page, StringComparison.Ordinal);
        Assert.Contains("data-parameter=\"" + BraintreeNonces.ParameterName + "\"", page, StringComparison.Ordinal);
        Assert.StartsWith("<!doctype html>", page, StringComparison.Ordinal);
    }

    /// <summary>
    /// The inline script is the same whatever the values are, so no value is ever written into code.
    /// </summary>
    [Fact]
    public void Render_DifferentValues_GiveTheSameScript()
    {
        string ScriptOf(string page)
        {
            var start = page.LastIndexOf("<script>", StringComparison.Ordinal);
            return page[start..];
        }

        var first = ScriptOf(Render("a", "https://a.example.com/x", "en"));
        var second = ScriptOf(Render("\"';alert(1)//", "https://b.example.com/y", "ru"));

        Assert.Equal(first, second);
    }

    /// <summary>
    /// A value with markup or quotes is encoded in its attribute.
    /// </summary>
    [Fact]
    public void Render_ValuesWithMarkup_AreEncoded()
    {
        var page = Render("\"><img src=x onerror=1>", "https://panel.example.com/r?a=1&b=2");

        Assert.DoesNotContain("<img", page, StringComparison.Ordinal);
        Assert.Contains("&quot;&gt;&lt;img src=x onerror=1&gt;", page, StringComparison.Ordinal);
        Assert.Contains("data-return=\"https://panel.example.com/r?a=1&amp;b=2\"", page, StringComparison.Ordinal);
    }

    /// <summary>
    /// The texts follow the language of the call, by its first two letters, and fall back to English.
    /// </summary>
    /// <param name="language">The language of the call.</param>
    /// <param name="expectedLang">The language of the page.</param>
    /// <param name="expectedPay">The pay button text.</param>
    [Theory]
    [InlineData("en", "en", ">Pay<")]
    [InlineData("ru-RU", "ru", ">Оплатить<")]
    [InlineData("HY", "hy", ">Վճարել<")]
    [InlineData("fr", "en", ">Pay<")]
    [InlineData("", "en", ">Pay<")]
    public void Render_Language_PicksTheTexts(string language, string expectedLang, string expectedPay)
    {
        var page = Render(language: language);

        Assert.Contains("<html lang=\"" + expectedLang + "\">", page, StringComparison.Ordinal);
        Assert.Contains(expectedPay, page, StringComparison.Ordinal);
    }
}
