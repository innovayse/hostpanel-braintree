using System.Text;

namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// Reads an <c>application/x-www-form-urlencoded</c> body, the form Braintree posts a webhook in. A name that appears more
/// than once keeps its first value, and a body that is not UTF-8 or has too many fields is unreadable.
/// </summary>
internal static class BraintreeFormBody
{
    /// <summary>
    /// The media type of a form body.
    /// </summary>
    public const string MediaType = "application/x-www-form-urlencoded";

    /// <summary>
    /// The most fields the body may hold.
    /// </summary>
    private const int MaxFields = 16;

    /// <summary>
    /// Reads the fields of a body.
    /// </summary>
    /// <param name="body">The raw body.</param>
    /// <returns>The fields by name, or <see langword="null"/> when the body is not a readable form.</returns>
    public static IReadOnlyDictionary<string, string>? Parse(ReadOnlyMemory<byte> body)
    {
        string text;
        try
        {
            text = new UTF8Encoding(false, true).GetString(body.Span);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }

        var parts = text.Split('&', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length > MaxFields)
        {
            return null;
        }

        Dictionary<string, string> fields = new(StringComparer.Ordinal);
        foreach (var part in parts)
        {
            var equals = part.IndexOf('=');
            var name = Decode(equals < 0 ? part : part[..equals]);
            var value = Decode(equals < 0 ? string.Empty : part[(equals + 1)..]);
            fields.TryAdd(name, value);
        }

        return fields;
    }

    /// <summary>
    /// Tells whether a media type is the form media type, with or without parameters.
    /// </summary>
    /// <param name="contentType">The media type of the body, or <see langword="null"/> for none.</param>
    /// <returns><see langword="true"/> for a form body.</returns>
    public static bool IsForm(string? contentType)
    {
        if (contentType is null)
        {
            return false;
        }

        var semicolon = contentType.IndexOf(';');
        var mediaType = (semicolon < 0 ? contentType : contentType[..semicolon]).Trim();
        return string.Equals(mediaType, MediaType, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Decodes one form component: a plus is a space, and percent escapes are UTF-8. An escape that is not valid stays as
    /// it is, so a signature or payload damaged that way fails verification instead of being repaired.
    /// </summary>
    /// <param name="component">The encoded text.</param>
    /// <returns>The decoded text.</returns>
    private static string Decode(string component)
    {
        return Uri.UnescapeDataString(component.Replace('+', ' '));
    }
}
