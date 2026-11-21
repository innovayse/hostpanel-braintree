using System.Net.Mail;

namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// Makes the details of the payer a charge carries out of what the host knows. The host's values are personal data and
/// of any shape, so each one is cleaned or left out here, in one place, and never reaches Braintree as it came.
/// </summary>
internal static class BraintreeCustomers
{
    /// <summary>
    /// The most characters Braintree keeps of a first or last name.
    /// </summary>
    public const int MaxNameLength = 255;

    /// <summary>
    /// The most characters an e-mail address has.
    /// </summary>
    public const int MaxEmailLength = 254;

    /// <summary>
    /// The most digits a phone number has: the limit of an international number.
    /// </summary>
    public const int MaxPhoneDigits = 15;

    /// <summary>
    /// The fewest digits a phone number has to be worth sending.
    /// </summary>
    public const int MinPhoneDigits = 5;

    /// <summary>
    /// The characters besides digits a phone number may carry.
    /// </summary>
    private const string PhoneSeparators = "+-(). ";

    /// <summary>
    /// Makes the details of the payer.
    /// </summary>
    /// <param name="name">The full name or company name; may be <see langword="null"/>.</param>
    /// <param name="email">The e-mail address; may be <see langword="null"/>.</param>
    /// <param name="phone">The phone number as the client entered it; may be <see langword="null"/>.</param>
    /// <returns>The details, or <see langword="null"/> when none of the three is usable.</returns>
    public static BraintreeCustomerDetails? From(string? name, string? email, string? phone)
    {
        var (first, last) = SplitName(name);
        var details = new BraintreeCustomerDetails(first, last, CleanEmail(email), CleanPhone(phone));
        return details.FirstName is null && details.Email is null && details.PhoneNumber is null
            ? null
            : details;
    }

    /// <summary>
    /// Splits a full name at its first space: the first word is the first name and the rest the last name. A name of
    /// one word is a first name only, which is also what a company name becomes.
    /// </summary>
    /// <param name="name">The full name; may be <see langword="null"/>.</param>
    /// <returns>The first and the last name; each is <see langword="null"/> when there is none.</returns>
    private static (string? First, string? Last) SplitName(string? name)
    {
        var words = (name ?? string.Empty)
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(word => new string(word.Where(character => !char.IsControl(character)).ToArray()))
            .Where(word => word.Length > 0)
            .ToArray();
        return words.Length switch
        {
            0 => (null, null),
            1 => (BraintreeText.Truncate(words[0], MaxNameLength), null),
            _ => (
                BraintreeText.Truncate(words[0], MaxNameLength),
                BraintreeText.Truncate(string.Join(' ', words.Skip(1)), MaxNameLength)),
        };
    }

    /// <summary>
    /// Keeps an e-mail address only when it is a plain address: nothing else in the text, no display name.
    /// </summary>
    /// <param name="email">The address; may be <see langword="null"/>.</param>
    /// <returns>The trimmed address, or <see langword="null"/> when it is not one.</returns>
    private static string? CleanEmail(string? email)
    {
        var trimmed = email?.Trim();
        return trimmed is { Length: > 0 and <= MaxEmailLength }
            && MailAddress.TryCreate(trimmed, out var address)
            && string.Equals(address.Address, trimmed, StringComparison.Ordinal)
                ? trimmed
                : null;
    }

    /// <summary>
    /// Keeps a phone number only when it holds nothing but digits and the usual separators, and has the digits of a
    /// real number.
    /// </summary>
    /// <param name="phone">The number; may be <see langword="null"/>.</param>
    /// <returns>The trimmed number, or <see langword="null"/> when it is not one.</returns>
    private static string? CleanPhone(string? phone)
    {
        var trimmed = phone?.Trim();
        if (string.IsNullOrEmpty(trimmed)
            || !trimmed.All(character => char.IsAsciiDigit(character) || PhoneSeparators.Contains(character)))
        {
            return null;
        }

        var digits = trimmed.Count(char.IsAsciiDigit);
        return digits is >= MinPhoneDigits and <= MaxPhoneDigits ? trimmed : null;
    }
}
