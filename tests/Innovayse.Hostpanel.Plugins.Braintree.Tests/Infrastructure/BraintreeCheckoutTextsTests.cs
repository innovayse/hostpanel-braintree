using System.Text.Json;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Infrastructure;

/// <summary>
/// The texts of the checkout page come from the locales of the manifest, the one place the plugin keeps its texts.
/// </summary>
public sealed class BraintreeCheckoutTextsTests
{
    /// <summary>
    /// The texts follow the language of the call, by its first two letters, and fall back to English.
    /// </summary>
    /// <param name="language">The language of the call.</param>
    /// <param name="expectedLanguage">The language of the texts.</param>
    [Theory]
    [InlineData("en", "en")]
    [InlineData("ru-RU", "ru")]
    [InlineData("HY", "hy")]
    [InlineData("fr", "en")]
    [InlineData("", "en")]
    public void For_Language_PicksTheLanguageOrEnglish(string language, string expectedLanguage)
    {
        Assert.Equal(expectedLanguage, BraintreeCheckoutTexts.For(language).Language);
    }

    /// <summary>
    /// Every text of a language is the one the shipped manifest holds under its key, so the page repeats none of them.
    /// </summary>
    /// <param name="language">The language.</param>
    [Theory]
    [InlineData("en")]
    [InlineData("ru")]
    [InlineData("hy")]
    public void For_EveryLanguage_IsTheTextOfTheShippedManifest(string language)
    {
        using var manifest = RepositoryFiles.ManifestDocument();
        var locale = manifest.RootElement.GetProperty("locales").GetProperty(language);

        var text = BraintreeCheckoutTexts.For(language);

        Assert.Equal(locale.GetProperty(BraintreeCheckoutTexts.TitleKey).GetString(), text.Title);
        Assert.Equal(locale.GetProperty(BraintreeCheckoutTexts.PayKey).GetString(), text.Pay);
        Assert.Equal(locale.GetProperty(BraintreeCheckoutTexts.FailureKey).GetString(), text.Failure);
    }

    /// <summary>
    /// The manifest embedded in the assembly is the file the repository ships, so the page never reads stale texts.
    /// </summary>
    [Fact]
    public void ManifestResource_TheEmbeddedManifest_IsTheShippedFile()
    {
        using var stream = typeof(BraintreeCheckoutTexts).Assembly
            .GetManifestResourceStream(BraintreeCheckoutTexts.ManifestResourceName);
        Assert.NotNull(stream);
        using var embedded = JsonDocument.Parse(stream);
        using var shipped = RepositoryFiles.ManifestDocument();

        Assert.Equal(shipped.RootElement.GetRawText(), embedded.RootElement.GetRawText());
    }
}
