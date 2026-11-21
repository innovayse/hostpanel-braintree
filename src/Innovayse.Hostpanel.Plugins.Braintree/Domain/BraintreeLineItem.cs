namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// One line of the invoice a charge reports to Braintree, already checked to be one Braintree accepts.
/// </summary>
/// <param name="Name">The name of the line, at most <see cref="BraintreeLineItems.MaxNameLength"/> characters.</param>
/// <param name="Quantity">The number of units, a whole number of at least one.</param>
/// <param name="UnitAmountMinor">The price of one unit in minor units, above zero.</param>
internal sealed record BraintreeLineItem(string Name, int Quantity, long UnitAmountMinor)
{
    /// <summary>
    /// Works out the price of the whole line.
    /// </summary>
    /// <returns>The quantity times the price of one unit, in minor units.</returns>
    /// <exception cref="OverflowException">The total does not fit a whole number of minor units.</exception>
    public long TotalMinor()
    {
        return checked(Quantity * UnitAmountMinor);
    }
}
