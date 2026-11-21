using Hostpanel.Sdk.Plugins.Payment;

namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// Makes the lines a charge reports to Braintree out of the lines of the invoice. The lines are optional information,
/// so they are sent only when all of them are right: a set that does not add up to the amount charged, or that
/// Braintree could refuse, is left out whole and the charge goes on without it.
/// </summary>
internal static class BraintreeLineItems
{
    /// <summary>
    /// The most characters the name of a line has at Braintree (a card payment; PayPal allows more).
    /// </summary>
    public const int MaxNameLength = 35;

    /// <summary>
    /// The most lines the plugin sends. Braintree takes 249, but the lines live in the plugin's own store, whose values
    /// the host caps in size, and a payment must never fail to start over information that only helps.
    /// </summary>
    public const int MaxLines = 50;

    /// <summary>
    /// Makes the lines of a payment.
    /// </summary>
    /// <param name="lines">The lines of the invoice; may be <see langword="null"/> or empty.</param>
    /// <param name="amountMinor">The amount charged, in minor units.</param>
    /// <returns>
    /// The lines, or <see langword="null"/> when there are none, there are more than <see cref="MaxLines"/>, a line is
    /// not a whole number of units of a price above zero with a name, or the lines do not add up to the amount.
    /// </returns>
    public static IReadOnlyList<BraintreeLineItem>? From(IReadOnlyList<PaymentInvoiceLine>? lines, long amountMinor)
    {
        if (lines is not { Count: > 0 and <= MaxLines })
        {
            return null;
        }

        var items = new List<BraintreeLineItem>(lines.Count);
        var total = 0L;
        foreach (var line in lines)
        {
            var item = Read(line);
            if (item is null)
            {
                return null;
            }

            try
            {
                total = checked(total + item.TotalMinor());
            }
            catch (OverflowException)
            {
                return null;
            }

            items.Add(item);
        }

        return total == amountMinor ? items : null;
    }

    /// <summary>
    /// Reads one line.
    /// </summary>
    /// <param name="line">The line of the invoice.</param>
    /// <returns>The line as Braintree takes it, or <see langword="null"/> when the line is not usable.</returns>
    private static BraintreeLineItem? Read(PaymentInvoiceLine? line)
    {
        if (line is null
            || line.Quantity < 1
            || line.Quantity > int.MaxValue
            || decimal.Truncate(line.Quantity) != line.Quantity
            || line.UnitAmountMinor <= 0)
        {
            return null;
        }

        var name = Name(line.Description);
        return name.Length == 0
            ? null
            : new BraintreeLineItem(name, (int)line.Quantity, line.UnitAmountMinor);
    }

    /// <summary>
    /// Makes the name of a line: trimmed, without control characters, cut to <see cref="MaxNameLength"/> characters
    /// without splitting a surrogate pair.
    /// </summary>
    /// <param name="description">The description of the line; may be <see langword="null"/>.</param>
    /// <returns>The name; empty when the description holds nothing to show.</returns>
    private static string Name(string? description)
    {
        var clean = new string((description ?? string.Empty).Where(character => !char.IsControl(character)).ToArray())
            .Trim();
        return BraintreeText.Truncate(clean, MaxNameLength).TrimEnd();
    }
}
