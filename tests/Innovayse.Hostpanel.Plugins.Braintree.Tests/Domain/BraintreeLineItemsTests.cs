using System.Globalization;
using Hostpanel.Sdk.Plugins.Payment;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// The lines of a charge: sent only when they are all right and add up to the amount.
/// </summary>
public sealed class BraintreeLineItemsTests
{
    /// <summary>
    /// Lines of whole units that add up to the amount are all kept, in order.
    /// </summary>
    [Fact]
    public void From_LinesThatAddUp_AreKeptInOrder()
    {
        var lines = new[] { new PaymentInvoiceLine("Hosting", 2, 300), new PaymentInvoiceLine("Domain", 1, 400) };

        var items = BraintreeLineItems.From(lines, 1000);

        Assert.NotNull(items);
        Assert.Equal(new BraintreeLineItem("Hosting", 2, 300), items[0]);
        Assert.Equal(new BraintreeLineItem("Domain", 1, 400), items[1]);
        Assert.Equal(600, items[0].TotalMinor());
    }

    /// <summary>
    /// No lines, or an empty list, is no lines.
    /// </summary>
    [Fact]
    public void From_NoLines_GivesNone()
    {
        Assert.Null(BraintreeLineItems.From(null, 1000));
        Assert.Null(BraintreeLineItems.From([], 1000));
    }

    /// <summary>
    /// A set that does not add up to the amount is left out whole.
    /// </summary>
    [Fact]
    public void From_LinesThatDoNotAddUp_GiveNone()
    {
        Assert.Null(BraintreeLineItems.From([new PaymentInvoiceLine("Hosting", 1, 999)], 1000));
    }

    /// <summary>
    /// One line Braintree would refuse leaves out the whole set: a fractional or zero quantity, a price that is not
    /// above zero, or a name with nothing to show.
    /// </summary>
    /// <param name="description">The description of the line.</param>
    /// <param name="quantity">The quantity of the line.</param>
    /// <param name="unitAmountMinor">The price of one unit.</param>
    [Theory]
    [InlineData("Hosting", "1.5", 1000)]
    [InlineData("Hosting", "0", 1000)]
    [InlineData("Hosting", "1", 0)]
    [InlineData("Hosting", "1", -5)]
    [InlineData("  ", "1", 1000)]
    [InlineData(null, "1", 1000)]
    public void From_ALineBraintreeWouldRefuse_GivesNone(string? description, string quantity, long unitAmountMinor)
    {
        var units = decimal.Parse(quantity, CultureInfo.InvariantCulture);
        var line = new PaymentInvoiceLine(description!, units, unitAmountMinor);

        Assert.Null(BraintreeLineItems.From([line], 1000));
    }

    /// <summary>
    /// More lines than the plugin sends leaves out the set, and exactly that many are kept.
    /// </summary>
    [Fact]
    public void From_MoreLinesThanTheLimit_GiveNone()
    {
        var atLimit = Enumerable.Repeat(new PaymentInvoiceLine("Item", 1, 10), BraintreeLineItems.MaxLines).ToList();
        var over = Enumerable.Repeat(new PaymentInvoiceLine("Item", 1, 10), BraintreeLineItems.MaxLines + 1).ToList();

        Assert.NotNull(BraintreeLineItems.From(atLimit, 10L * BraintreeLineItems.MaxLines));
        Assert.Null(BraintreeLineItems.From(over, 10L * (BraintreeLineItems.MaxLines + 1)));
    }

    /// <summary>
    /// A total that does not fit a whole number of minor units leaves out the set instead of wrapping around.
    /// </summary>
    [Fact]
    public void From_TotalThatOverflows_GivesNone()
    {
        var lines = new[] { new PaymentInvoiceLine("Item", 2, long.MaxValue) };

        Assert.Null(BraintreeLineItems.From(lines, 1000));
    }

    /// <summary>
    /// A name is trimmed, loses its control characters and is cut to the limit without splitting a surrogate pair.
    /// </summary>
    [Fact]
    public void From_LongName_IsCutWithoutSplittingASurrogatePair()
    {
        var name = new string('a', BraintreeLineItems.MaxNameLength - 1) + "\U0001F600 more\t";

        var items = BraintreeLineItems.From([new PaymentInvoiceLine(name, 1, 1000)], 1000);

        Assert.NotNull(items);
        Assert.Equal(new string('a', BraintreeLineItems.MaxNameLength - 1), items[0].Name);
    }
}
