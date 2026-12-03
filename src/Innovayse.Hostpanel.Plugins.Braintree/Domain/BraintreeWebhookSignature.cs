using System.Security.Cryptography;
using System.Text;

namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// Verifies the <c>bt_signature</c> of a webhook over its <c>bt_payload</c> before anything reads the payload, as
/// Braintree's own server libraries do: the signature is a list of <c>public_key|hex</c> pairs joined by <c>&amp;</c>, and
/// the pair of the configured public key must hold the lower case hex HMAC-SHA1 of the payload, keyed with the SHA-1
/// digest of the private key. Braintree may sign the payload with a trailing line feed, so both forms are tried. The
/// comparison takes the same time whatever the signature holds, and the keys never leave this type.
/// </summary>
internal sealed class BraintreeWebhookSignature
{
    /// <summary>
    /// The most pairs a signature may hold; Braintree sends one per API key of the account.
    /// </summary>
    private const int MaxPairs = 16;

    /// <summary>
    /// The longest payload the verifier reads.
    /// </summary>
    private const int MaxPayloadLength = 64 * 1024;

    /// <summary>
    /// The character that splits the pairs of a signature.
    /// </summary>
    private const char PairSeparator = '&';

    /// <summary>
    /// The character that splits a public key from its signature inside a pair.
    /// </summary>
    private const char KeySeparator = '|';

    /// <summary>
    /// The line feed Braintree may sign the payload with.
    /// </summary>
    private const string LineFeed = "\n";

    /// <summary>
    /// The public key whose pair is checked.
    /// </summary>
    private readonly string _publicKey;

    /// <summary>
    /// The HMAC key: the SHA-1 digest of the private key.
    /// </summary>
    private readonly byte[] _hmacKey;

    /// <summary>
    /// Initializes the verifier for one API key pair.
    /// </summary>
    /// <param name="publicKey">The public key of the API key pair.</param>
    /// <param name="privateKey">The private key of the API key pair.</param>
    /// <exception cref="ArgumentException">A key is empty.</exception>
    public BraintreeWebhookSignature(string publicKey, string privateKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(publicKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(privateKey);

        _publicKey = publicKey;
        _hmacKey = SHA1.HashData(Encoding.UTF8.GetBytes(privateKey));
    }

    /// <summary>
    /// Tells whether a payload carries a valid signature of this account.
    /// </summary>
    /// <param name="signature">The <c>bt_signature</c> value.</param>
    /// <param name="payload">The <c>bt_payload</c> value.</param>
    /// <returns><see langword="true"/> only when the pair of the configured public key matches the payload.</returns>
    public bool IsValid(string? signature, string? payload)
    {
        // Braintree's libraries refuse a payload with any character outside base64 and line feeds before they check it.
        if (string.IsNullOrEmpty(signature)
            || string.IsNullOrEmpty(payload)
            || payload.Length > MaxPayloadLength
            || !payload.All(IsPayloadCharacter))
        {
            return false;
        }

        var pairs = signature.Split(PairSeparator);
        if (pairs.Length > MaxPairs)
        {
            return false;
        }

        foreach (var pair in pairs)
        {
            var bar = pair.IndexOf(KeySeparator);
            if (bar > 0 && string.Equals(pair[..bar], _publicKey, StringComparison.Ordinal))
            {
                var expected = Encoding.ASCII.GetBytes(pair[(bar + 1)..].ToLowerInvariant());
                return Matches(expected, payload) || Matches(expected, payload + LineFeed);
            }
        }

        return false;
    }

    /// <summary>
    /// Tells whether a character may appear in a payload: base64 text and line feeds.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for an allowed character.</returns>
    private static bool IsPayloadCharacter(char character)
    {
        return char.IsAsciiLetterOrDigit(character) || character is '+' or '/' or '=' or '\n';
    }

    /// <summary>
    /// Compares a signature with the one computed over a text, in constant time.
    /// </summary>
    /// <param name="expected">The lower case hex signature that was sent.</param>
    /// <param name="signed">The text that was signed.</param>
    /// <returns><see langword="true"/> when they are equal.</returns>
    private bool Matches(byte[] expected, string signed)
    {
        var computed = Encoding.ASCII.GetBytes(
            Convert.ToHexString(HMACSHA1.HashData(_hmacKey, Encoding.UTF8.GetBytes(signed))).ToLowerInvariant());
        return CryptographicOperations.FixedTimeEquals(computed, expected);
    }
}
