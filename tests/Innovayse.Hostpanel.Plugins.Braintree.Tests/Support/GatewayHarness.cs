using Hostpanel.Sdk.Plugins.Payment;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.Braintree.Application;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

/// <summary>
/// A gateway wired to the fake Braintree, an in-memory store and sandbox settings, ready for one test.
/// </summary>
internal sealed class GatewayHarness
{
    /// <summary>
    /// The public key every harness is configured with.
    /// </summary>
    public const string PublicKey = "pubkey-sandbox-0001";

    /// <summary>
    /// The private key every harness is configured with; tests assert it never leaks.
    /// </summary>
    public const string PrivateKey = "privkey-sandbox-VALUE-0002";

    /// <summary>
    /// The return address every payment the harness creates is given.
    /// </summary>
    public const string ReturnUrl = "https://panel.example.com/payments/return?invoice=1001";

    /// <summary>
    /// Initializes the harness.
    /// </summary>
    /// <param name="overrides">Settings to replace; a <see langword="null"/> value removes the setting.</param>
    public GatewayHarness(IReadOnlyDictionary<string, string?>? overrides = null)
    {
        var settings = new Dictionary<string, string?>
        {
            [Key(BraintreeConfigKeys.Mode)] = "sandbox",
            [Key(BraintreeConfigKeys.Currency)] = "USD",
            [Key(BraintreeConfigKeys.PublicKey)] = PublicKey,
            [Key(BraintreeConfigKeys.PrivateKey)] = PrivateKey,
        };
        foreach (var (name, value) in overrides ?? new Dictionary<string, string?>())
        {
            settings[Key(name)] = value;
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        Gateway = new BraintreePaymentGateway(configuration, Logger, new HttpClient(Handler), Store, Clock);
    }

    /// <summary>
    /// Gets the fake Braintree the gateway talks to.
    /// </summary>
    public FakeHttpMessageHandler Handler { get; } = new();

    /// <summary>
    /// Gets the logger the gateway writes to, which keeps every entry for assertions.
    /// </summary>
    public CapturingLogger<BraintreePaymentGateway> Logger { get; } = new();

    /// <summary>
    /// Gets the plugin store the gateway keeps pending payments in.
    /// </summary>
    public InMemoryPluginStore Store { get; } = new();

    /// <summary>
    /// Gets the clock the deadline of every call runs on; a test moves it.
    /// </summary>
    public FakeTimeProvider Clock { get; } = new();

    /// <summary>
    /// Gets the gateway under test.
    /// </summary>
    public BraintreePaymentGateway Gateway { get; }

    /// <summary>
    /// Creates a payment the way the host does.
    /// </summary>
    /// <param name="amountMinor">The amount in minor units.</param>
    /// <param name="orderNumber">The order number of the invoice.</param>
    /// <returns>The session the gateway answered.</returns>
    public async Task<PaymentSession> CreatePaymentAsync(long amountMinor = 1000, string orderNumber = "INV-1001")
    {
        var instruction = new PaymentInstruction(orderNumber, amountMinor, ReturnUrl, "Invoice", "en");
        return await Gateway.CreatePaymentAsync(instruction, CancellationToken.None);
    }

    /// <summary>
    /// Builds the full configuration key of a setting, the way the SDK base class reads it.
    /// </summary>
    /// <param name="name">The setting key.</param>
    /// <returns>The key.</returns>
    private static string Key(string name)
    {
        return $"integration:{BraintreePaymentGateway.PluginId}:{name}";
    }
}
