namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// The statement descriptor name a charge carries, which the card statement shows. Braintree's dynamic descriptor
/// name is a company part, a star and a product part, in 22 characters at most.
/// </summary>
internal static class BraintreeDescriptors
{
    /// <summary>
    /// The most characters a descriptor name has.
    /// </summary>
    public const int MaxNameLength = 22;

    /// <summary>
    /// The shortest descriptor name: one character each side of the star.
    /// </summary>
    public const int MinNameLength = 3;

    /// <summary>
    /// The character that separates the company part from the product part.
    /// </summary>
    private const char Separator = '*';

    /// <summary>
    /// Tells whether a text can be a descriptor name.
    /// </summary>
    /// <param name="value">The text; may be <see langword="null"/>.</param>
    /// <returns>
    /// <see langword="true"/> for <see cref="MinNameLength"/> to <see cref="MaxNameLength"/> printable ASCII
    /// characters with exactly one star that is neither the first nor the last.
    /// </returns>
    public static bool IsWellFormedName(string? value)
    {
        if (value is not { Length: >= MinNameLength and <= MaxNameLength } || !value.All(IsPrintable))
        {
            return false;
        }

        var star = value.IndexOf(Separator);
        return star > 0 && star < value.Length - 1 && value.IndexOf(Separator, star + 1) < 0;
    }

    /// <summary>
    /// Tells whether a character is printable ASCII.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for a character from the space to the tilde.</returns>
    private static bool IsPrintable(char character)
    {
        return character is >= ' ' and <= '~';
    }
}
