using System.Text.Json;
using System.Text.Json.Serialization;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Manifest;
using Hostpanel.Sdk.Plugins.Payment;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.Braintree.Application;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure;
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
        Assert.True(manifest.ShowInIntegrations);
    }

    /// <summary>
    /// The capabilities and the one callback the manifest declares are exactly the interfaces the class implements.
    /// </summary>
    [Fact]
    public void Manifest_TheShippedFile_DeclaresTheCheckoutCallbackAndThePaymentReturn()
    {
        var manifest = Load();

        Assert.Equal(
            new[] { PluginCapabilities.Endpoints, PluginCapabilities.PaymentReturn },
            manifest.Capabilities.ToArray());
        var route = Assert.Single(manifest.Api.Callbacks);
        Assert.Equal(PluginRouteMethod.Get, route.Method);
        Assert.Equal(BraintreeRoutes.CheckoutRoute, route.Path);
        Assert.Empty(manifest.Api.CallbackProblems());
        Assert.Empty(manifest.Api.Client);
        Assert.Empty(manifest.Api.Admin);
        Assert.True(typeof(IPluginEndpoints).IsAssignableFrom(typeof(BraintreePaymentGateway)));
        Assert.True(typeof(IPaymentReturnPlugin).IsAssignableFrom(typeof(BraintreePaymentGateway)));
    }

    /// <summary>
    /// The origins of the checkout page include the one the Drop-in script is loaded from.
    /// </summary>
    [Fact]
    public void Manifest_TheExternalOrigins_IncludeTheDropInScriptOrigin()
    {
        var script = new Uri(BraintreeCheckoutPage.DropInScriptUrl);

        Assert.Contains(script.GetLeftPart(UriPartial.Authority), Load().ExternalOrigins);
        Assert.All(Load().ExternalOrigins, origin => Assert.StartsWith("https://", origin, StringComparison.Ordinal));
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
    /// The offered currencies are exactly the ones the code knows, and the default is one of them.
    /// </summary>
    [Fact]
    public void Manifest_TheOfferedCurrencies_AreExactlyTheOnesTheCodeKnows()
    {
        var currency = Load().GetSettings().Single(s => s.Key == BraintreeConfigKeys.Currency);
        var offered = currency.Options.Select(o => o.Value).Order(StringComparer.Ordinal).ToArray();

        Assert.Equal(BraintreeCurrencies.All.Select(c => c.Alpha).Order(StringComparer.Ordinal).ToArray(), offered);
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
}
