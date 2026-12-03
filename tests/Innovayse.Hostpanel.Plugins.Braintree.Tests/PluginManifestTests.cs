using System.Text.Json;
using System.Text.Json.Serialization;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Hostpanel.Sdk.Plugins.Manifest;
using Hostpanel.Sdk.Plugins.Payment;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.Braintree.Application;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests;

/// <summary>
/// The shipped <c>plugin.json</c> against the code: what it declares is what the plugin class does and reads.
/// </summary>
public sealed class PluginManifestTests
{
    /// <summary>
    /// The icon path the manifest must name.
    /// </summary>
    private const string IconPath = "assets/icon.svg";

    /// <summary>
    /// The XML namespace of namespace declarations, which are not attributes of the icon.
    /// </summary>
    private const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";

    /// <summary>
    /// The SVG namespace.
    /// </summary>
    private const string SvgNamespace = "http://www.w3.org/2000/svg";

    /// <summary>
    /// The first SDK minor version that has the browser step, the return plugin and the plugin HTTP helper.
    /// </summary>
    private const int FirstSdkMinorWithBrowserStep = 7;

    /// <summary>
    /// The serializer options that read the manifest the way the SDK does.
    /// </summary>
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>
    /// Reads the shipped manifest into the SDK model.
    /// </summary>
    /// <returns>The manifest.</returns>
    private static PluginManifest Load()
    {
        return JsonSerializer.Deserialize<PluginManifest>(RepositoryFiles.ManifestText(), Options)
            ?? throw new InvalidOperationException("The manifest did not read.");
    }

    /// <summary>
    /// The manifest is a version 2 payment plugin that is shown in the integrations.
    /// </summary>
    [Fact]
    public void Manifest_TheShippedFile_DeclaresAV2PaymentPlugin()
    {
        var manifest = Load();

        Assert.Equal(2, manifest.ManifestVersion);
        Assert.Equal(PluginType.Payment, manifest.Type);
        Assert.Equal(BraintreePaymentGateway.PluginId, manifest.Id);
        Assert.Matches("^[a-z0-9-]{1,64}$", manifest.Id);
        Assert.Equal("1.0", manifest.SdkVersion);
        Assert.Equal("3.19.0", manifest.SdkPackageVersion);
        Assert.True(manifest.ShowInIntegrations);
    }

    /// <summary>
    /// The capabilities and the two callbacks the manifest declares, the checkout page and the webhook, are exactly the
    /// interfaces the class implements.
    /// </summary>
    [Fact]
    public void Manifest_TheShippedFile_DeclaresTheCheckoutAndWebhookCallbacksAndThePaymentReturn()
    {
        var manifest = Load();

        Assert.Equal(
            new[] { PluginCapabilities.Endpoints, PluginCapabilities.PaymentReturn },
            manifest.Capabilities.ToArray());
        Assert.Equal(2, manifest.Api.Callbacks.Count);
        Assert.Contains(
            manifest.Api.Callbacks,
            route => route.Method == PluginRouteMethod.Get && route.Path == BraintreeRoutes.CheckoutRoute);
        Assert.Contains(
            manifest.Api.Callbacks,
            route => route.Method == PluginRouteMethod.Post && route.Path == BraintreeRoutes.WebhookRoute);
        Assert.Empty(manifest.Api.CallbackProblems());
        Assert.Empty(manifest.Api.Client);
        Assert.Empty(manifest.Api.Admin);
        Assert.True(typeof(IPluginEndpoints).IsAssignableFrom(typeof(BraintreePaymentGateway)));
        Assert.True(typeof(IPaymentReturnPlugin).IsAssignableFrom(typeof(BraintreePaymentGateway)));
    }

    /// <summary>
    /// The origins of the checkout page are every origin Drop-in talks to: its script, its assets, the API and the
    /// client analytics, for the sandbox and for production, and the origins of the PayPal and Google Pay wallets.
    /// </summary>
    [Fact]
    public void Manifest_TheExternalOrigins_ListEveryDropInOrigin()
    {
        var script = new Uri(BraintreeDropIn.ScriptUrl);
        string[] expected =
        [
            script.GetLeftPart(UriPartial.Authority),
            "https://assets.braintreegateway.com",
            "https://api.braintreegateway.com",
            "https://api.sandbox.braintreegateway.com",
            "https://client-analytics.braintreegateway.com",
            "https://client-analytics.sandbox.braintreegateway.com",
            "https://payments.braintree-api.com",
            "https://payments.sandbox.braintree-api.com",
            "https://www.paypal.com",
            "https://www.paypalobjects.com",
            "https://checkout.paypal.com",
            new Uri(BraintreeDropIn.GooglePayScriptUrl).GetLeftPart(UriPartial.Authority),
            "https://payments.google.com",
        ];

        Assert.Equal(
            expected.Order(StringComparer.Ordinal).ToArray(),
            Load().ExternalOrigins.Order(StringComparer.Ordinal).ToArray());
    }

    /// <summary>
    /// The plugin needs the host release that runs the browser step.
    /// </summary>
    [Fact]
    public void Manifest_TheMinimumHost_IsTheOneWithTheBrowserStep()
    {
        using var manifest = RepositoryFiles.ManifestDocument();

        Assert.Equal("0.12.0", manifest.RootElement.GetProperty("minHostVersion").GetString());
    }

    /// <summary>
    /// The public constructor asks the host for the store the pending payments are kept in.
    /// </summary>
    [Fact]
    public void Gateway_ThePublicConstructor_AsksTheHostForItsStore()
    {
        var constructor = Assert.Single(typeof(BraintreePaymentGateway).GetConstructors());

        Assert.Contains(constructor.GetParameters(), parameter => parameter.ParameterType == typeof(IPluginStore));
    }

    /// <summary>
    /// The plugin is built against the SDK that has the browser step.
    /// </summary>
    [Fact]
    public void Plugin_TheAssembly_IsBuiltAgainstSdkThreeSeven()
    {
        var sdk = typeof(
            BraintreePaymentGateway).Assembly.GetReferencedAssemblies().Single(name => name.Name == "Hostpanel.Sdk");

        Assert.Equal(3, sdk.Version?.Major);
        Assert.True(sdk.Version?.Minor >= FirstSdkMinorWithBrowserStep);
    }

    /// <summary>
    /// The entry point is the payment gateway class of the plugin assembly.
    /// </summary>
    [Fact]
    public void Manifest_TheEntryPoint_IsThePaymentGateway()
    {
        var manifest = Load();

        var type = typeof(BraintreePaymentGateway).Assembly.GetType(manifest.EntryPoint);

        Assert.Equal(typeof(BraintreePaymentGateway), type);
        Assert.True(typeof(IPaymentPlugin).IsAssignableFrom(type));
    }

    /// <summary>
    /// The version of the manifest is the version of the assembly.
    /// </summary>
    [Fact]
    public void Manifest_TheVersion_MatchesTheAssembly()
    {
        var assemblyVersion = typeof(BraintreePaymentGateway).Assembly.GetName().Version
            ?? throw new InvalidOperationException("The assembly has no version.");

        Assert.Equal(
            Version.Parse(Load().Version),
            new Version(assemblyVersion.Major, assemblyVersion.Minor, assemblyVersion.Build));
    }

    /// <summary>
    /// The private key is a secret, the keys and the account are required or optional as the code needs, and the select
    /// settings carry the words the code reads.
    /// </summary>
    [Fact]
    public void Manifest_TheSettings_AreTyped()
    {
        var settings = Load().GetSettings().ToDictionary(s => s.Key);

        Assert.Equal(PluginSettingType.Secret, settings[BraintreeConfigKeys.PrivateKey].Type);
        Assert.True(settings[BraintreeConfigKeys.PrivateKey].Required);
        Assert.Equal(PluginSettingType.Text, settings[BraintreeConfigKeys.PublicKey].Type);
        Assert.True(settings[BraintreeConfigKeys.PublicKey].Required);
        Assert.Equal(PluginSettingType.Text, settings[BraintreeConfigKeys.MerchantAccountId].Type);
        Assert.False(settings[BraintreeConfigKeys.MerchantAccountId].Required);

        var mode = settings[BraintreeConfigKeys.Mode];
        Assert.Equal(PluginSettingType.Select, mode.Type);
        Assert.Equal(
            new[] { BraintreeModes.SandboxWord, BraintreeModes.LiveWord }, mode.Options.Select(o => o.Value).ToArray());
        Assert.Equal(BraintreeModes.SandboxWord, mode.Default);

        Assert.Equal(PluginSettingType.Select, settings[BraintreeConfigKeys.Currency].Type);
    }

    /// <summary>
    /// The settings the manifest declares are exactly the keys the code reads.
    /// </summary>
    [Fact]
    public void Manifest_TheDeclaredKeys_AreExactlyTheKeysTheCodeReads()
    {
        var declared = Load().GetSettings().Select(s => s.Key).Order(StringComparer.Ordinal).ToArray();
        var read = typeof(BraintreeConfigKeys)
            .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(read, declared);
    }

    /// <summary>
    /// The offered currencies are ones the code knows, and the default is one of them.
    /// </summary>
    [Fact]
    public void Manifest_TheOfferedCurrencies_AreOnesTheCodeKnows()
    {
        var currency = Load().GetSettings().Single(s => s.Key == BraintreeConfigKeys.Currency);
        var offered = currency.Options.Select(o => o.Value).ToList();

        Assert.Equal(offered.Count, offered.Distinct().Count());
        Assert.All(offered, alpha => Assert.NotNull(BraintreeCurrencies.FromAlpha(alpha)));
        Assert.Contains(currency.Default, offered);
    }

    /// <summary>
    /// A select setting defaults to one of its options.
    /// </summary>
    [Fact]
    public void Manifest_TheSelectDefaults_AreOptions()
    {
        foreach (var setting in Load().GetSettings().Where(s => s.Type == PluginSettingType.Select))
        {
            Assert.Contains(setting.Default, setting.Options.Select(o => o.Value));
        }
    }

    /// <summary>
    /// The three locales define the same keys with a text each.
    /// </summary>
    [Fact]
    public void Manifest_TheLocales_DefineTheSameTextKeys()
    {
        var locales = Load().Locales;

        Assert.Equal(new[] { "en", "hy", "ru" }, locales.Keys.Order(StringComparer.Ordinal).ToArray());
        foreach (var (name, texts) in locales)
        {
            Assert.Equal(
                locales["en"].Keys.Order(StringComparer.Ordinal).ToArray(),
                texts.Keys.Order(StringComparer.Ordinal).ToArray());
            Assert.All(
                texts.Values,
                text => Assert.False(string.IsNullOrWhiteSpace(text), $"A text of locale {name} is empty."));
        }
    }

    /// <summary>
    /// Every label and description of a setting is a key of the English locale.
    /// </summary>
    [Fact]
    public void Manifest_TheSettingTexts_AreKeysOfTheEnglishLocale()
    {
        var manifest = Load();

        foreach (var setting in manifest.GetSettings())
        {
            Assert.Contains(setting.Label, manifest.Locales["en"].Keys);
            Assert.NotNull(setting.Description);
            Assert.Contains(setting.Description, manifest.Locales["en"].Keys);
        }
    }

    /// <summary>
    /// The icon is a plain SVG inside the package: no script, no event handler and no external reference.
    /// </summary>
    [Fact]
    public void Manifest_TheIcon_IsAPlainSvgInsideThePackage()
    {
        using var manifest = RepositoryFiles.ManifestDocument();
        var icon = manifest.RootElement.GetProperty("icon").GetString();

        Assert.Equal(IconPath, icon);
        Assert.Matches("^#[0-9a-fA-F]{6}$", manifest.RootElement.GetProperty("color").GetString());

        var path = RepositoryFiles.ProjectPath("assets", "icon.svg");
        Assert.True(File.Exists(path), "The icon named by plugin.json must exist in the project.");

        // XDocument.Load refuses a DTD by default, so an entity cannot pull in anything external.
        var root = System.Xml.Linq.XDocument.Load(
            path).Root ?? throw new InvalidOperationException("The icon has no root.");
        Assert.Equal("svg", root.Name.LocalName);
        Assert.Equal(SvgNamespace, root.Name.NamespaceName);
        Assert.Equal("img", root.Attribute("role")?.Value);
        Assert.Equal("Braintree", root.Elements().Single(element => element.Name.LocalName == "title").Value);

        string[] forbidden = ["script", "foreignObject", "iframe", "object", "embed", "image", "a", "animate", "set"];
        foreach (var element in root.DescendantsAndSelf())
        {
            Assert.DoesNotContain(element.Name.LocalName, forbidden);

            foreach (var attribute in element.Attributes())
            {
                Assert.False(
                    attribute.Name.LocalName.StartsWith("on", StringComparison.OrdinalIgnoreCase),
                    $"Event handler {attribute.Name.LocalName} is not allowed.");

                if (attribute.Name.LocalName.Equals("href", StringComparison.OrdinalIgnoreCase))
                {
                    Assert.StartsWith("#", attribute.Value);
                }

                if (attribute.Name.LocalName != "xmlns" && attribute.Name.NamespaceName != XmlnsNamespace)
                {
                    Assert.DoesNotContain("javascript:", attribute.Value, StringComparison.OrdinalIgnoreCase);
                    Assert.DoesNotContain("http:", attribute.Value, StringComparison.OrdinalIgnoreCase);
                    Assert.DoesNotContain("https:", attribute.Value, StringComparison.OrdinalIgnoreCase);
                    Assert.DoesNotContain("data:", attribute.Value, StringComparison.OrdinalIgnoreCase);
                }
            }
        }
    }

    /// <summary>
    /// The switches are boolean settings that are off until turned on, and the text settings are optional.
    /// </summary>
    [Fact]
    public void Manifest_TheFeatureSettings_AreOptionalAndOffByDefault()
    {
        var settings = Load().GetSettings().ToDictionary(s => s.Key);
        string[] switches =
        [
            BraintreeConfigKeys.ThreeDSecure,
            BraintreeConfigKeys.PayPal,
            BraintreeConfigKeys.GooglePay,
            BraintreeConfigKeys.DeviceData,
        ];

        foreach (var key in switches)
        {
            Assert.Equal(PluginSettingType.Boolean, settings[key].Type);
            Assert.False(settings[key].Required);
            Assert.Equal("false", settings[key].Default);
        }

        Assert.Equal(PluginSettingType.Text, settings[BraintreeConfigKeys.GooglePayMerchantId].Type);
        Assert.False(settings[BraintreeConfigKeys.GooglePayMerchantId].Required);
        Assert.Equal(PluginSettingType.Text, settings[BraintreeConfigKeys.DescriptorName].Type);
        Assert.False(settings[BraintreeConfigKeys.DescriptorName].Required);
    }

    /// <summary>
    /// The labels of the select options are keys of the locales, so a Russian or Armenian administrator reads them in
    /// their language.
    /// </summary>
    [Fact]
    public void Manifest_TheOptionLabels_AreLocaleKeys()
    {
        var manifest = Load();

        var mode = manifest.GetSettings().Single(s => s.Key == BraintreeConfigKeys.Mode);
        foreach (var option in mode.Options)
        {
            foreach (var locale in manifest.Locales.Values)
            {
                Assert.Contains(option.Label, locale.Keys);
            }
        }
    }

    /// <summary>
    /// The three locales hold the texts of the checkout page, which the page reads from the manifest.
    /// </summary>
    [Fact]
    public void Manifest_TheLocales_HoldTheCheckoutPageTexts()
    {
        foreach (var texts in Load().Locales.Values)
        {
            Assert.Contains("checkout.title", texts.Keys);
            Assert.Contains("checkout.pay", texts.Keys);
            Assert.Contains("checkout.failure", texts.Keys);
        }
    }

    /// <summary>
    /// The gateway can be cancelled and asked for its status, which the host finds by the interfaces.
    /// </summary>
    [Fact]
    public void Gateway_TheOptionalInterfaces_AreImplemented()
    {
        Assert.True(typeof(IPaymentCancelPlugin).IsAssignableFrom(typeof(BraintreePaymentGateway)));
        Assert.True(typeof(IPluginStatus).IsAssignableFrom(typeof(BraintreePaymentGateway)));
    }
}
