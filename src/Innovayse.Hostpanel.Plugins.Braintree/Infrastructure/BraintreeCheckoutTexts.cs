using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure;

/// <summary>
/// The texts of the checkout page. They live once, in the <c>locales</c> of <c>plugin.json</c>, which the project also
/// embeds in the assembly, so the page and the admin screens read the same file and a language is added in one place.
/// </summary>
internal static class BraintreeCheckoutTexts
{
    /// <summary>
    /// The language used when the host's is not one the manifest has texts for.
    /// </summary>
    public const string DefaultLanguage = "en";

    /// <summary>
    /// The name the manifest is embedded under.
    /// </summary>
    public const string ManifestResourceName = "plugin.json";

    /// <summary>
    /// The locale key of the title of the page.
    /// </summary>
    public const string TitleKey = "checkout.title";

    /// <summary>
    /// The locale key of the pay button.
    /// </summary>
    public const string PayKey = "checkout.pay";

    /// <summary>
    /// The locale key of the message shown when the card form cannot be loaded.
    /// </summary>
    public const string FailureKey = "checkout.failure";

    /// <summary>
    /// The member of the manifest that holds the texts.
    /// </summary>
    private const string LocalesMember = "locales";

    /// <summary>
    /// The manifest read once; it cannot change while the plugin is loaded.
    /// </summary>
    private static readonly Lazy<Dictionary<string, Dictionary<string, string>>> Loaded = new(Read);

    /// <summary>
    /// Finds the texts of a language.
    /// </summary>
    /// <param name="language">The language of the host call, for example <c>ru</c> or <c>ru-RU</c>.</param>
    /// <returns>
    /// The texts in the language of the first two letters of <paramref name="language"/>, or in
    /// <see cref="DefaultLanguage"/> when the manifest has none for it.
    /// </returns>
    public static BraintreeCheckoutText For(string language)
    {
        var code = language.Length >= 2 ? language[..2].ToLowerInvariant() : string.Empty;
        var chosen = Loaded.Value.ContainsKey(code) ? code : DefaultLanguage;
        var texts = Loaded.Value[chosen];
        return new BraintreeCheckoutText(chosen, texts[TitleKey], texts[PayKey], texts[FailureKey]);
    }

    /// <summary>
    /// Reads the texts of every language from the embedded manifest.
    /// </summary>
    /// <returns>The texts by language code and key.</returns>
    /// <exception cref="InvalidOperationException">The manifest is not embedded in the assembly.</exception>
    private static Dictionary<string, Dictionary<string, string>> Read()
    {
        using var stream = typeof(BraintreeCheckoutTexts).Assembly.GetManifestResourceStream(ManifestResourceName)
            ?? throw new InvalidOperationException("The plugin manifest is not embedded in the assembly.");
        using var manifest = JsonDocument.Parse(stream);
        var languages = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        foreach (var language in manifest.RootElement.GetProperty(LocalesMember).EnumerateObject())
        {
            languages[language.Name] = language.Value.EnumerateObject()
                .Where(text => text.Value.ValueKind == JsonValueKind.String)
                .ToDictionary(text => text.Name, text => text.Value.GetString() ?? string.Empty);
        }

        return languages;
    }
}
