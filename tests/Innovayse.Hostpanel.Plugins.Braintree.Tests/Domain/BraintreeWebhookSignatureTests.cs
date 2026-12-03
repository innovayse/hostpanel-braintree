using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// The webhook signature check, as Braintree's server libraries compute it.
/// </summary>
public sealed class BraintreeWebhookSignatureTests
{
    /// <summary>
    /// The verifier under test, configured with the harness keys.
    /// </summary>
    private readonly BraintreeWebhookSignature _signature =
        new(GatewayHarness.PublicKey, GatewayHarness.PrivateKey);

    /// <summary>
    /// A payload signed with the configured keys verifies, with or without its trailing line feed.
    /// </summary>
    [Fact]
    public void IsValid_SignedByTheConfiguredKeys_IsTrue()
    {
        var payload = BraintreeWebhooks.Payload("check", null);

        Assert.True(_signature.IsValid(BraintreeWebhooks.Sign(payload), payload));
        Assert.True(_signature.IsValid(BraintreeWebhooks.Sign(payload), payload.TrimEnd('\n')));
    }

    /// <summary>
    /// The pair of the configured key is found among the pairs of other keys of the account.
    /// </summary>
    [Fact]
    public void IsValid_PairAmongOtherKeys_IsTrue()
    {
        var payload = BraintreeWebhooks.Payload("check", null);
        var signature = "pubkey-other|00ff&" + BraintreeWebhooks.Sign(payload);

        Assert.True(_signature.IsValid(signature, payload));
    }

    /// <summary>
    /// A wrong private key, another public key, a tampered payload, a payload with characters outside base64, and an
    /// empty value never verify.
    /// </summary>
    [Fact]
    public void IsValid_AnythingElse_IsFalse()
    {
        var payload = BraintreeWebhooks.Payload("check", null);

        Assert.False(_signature.IsValid(BraintreeWebhooks.Sign(payload, privateKey: "wrong"), payload));
        Assert.False(_signature.IsValid(BraintreeWebhooks.Sign(payload, publicKey: "pubkey-other"), payload));
        Assert.False(_signature.IsValid(BraintreeWebhooks.Sign(payload), "A" + payload));
        Assert.False(_signature.IsValid(BraintreeWebhooks.Sign(payload), payload + "<"));
        Assert.False(_signature.IsValid(GatewayHarness.PublicKey + "|", payload));
        Assert.False(_signature.IsValid(null, payload));
        Assert.False(_signature.IsValid(BraintreeWebhooks.Sign(payload), null));
    }

    /// <summary>
    /// A signature with more pairs than any account has is refused without being checked.
    /// </summary>
    [Fact]
    public void IsValid_TooManyPairs_IsFalse()
    {
        var payload = BraintreeWebhooks.Payload("check", null);
        var signature = string.Join("&", Enumerable.Repeat("pubkey-other|00", 16)) + "&" + BraintreeWebhooks.Sign(payload);

        Assert.False(_signature.IsValid(signature, payload));
    }
}
