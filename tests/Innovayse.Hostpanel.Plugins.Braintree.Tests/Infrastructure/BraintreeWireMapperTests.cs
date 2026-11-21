using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Dtos;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Infrastructure;

/// <summary>
/// The amounts Braintree writes as decimal text become minor units exactly, or nothing: the text is read with the SDK's
/// <c>PluginMoney</c> and what it refuses stays unknown, never zero and never rounded.
/// </summary>
public sealed class BraintreeWireMapperTests
{
    /// <summary>
    /// Builds a refund as Braintree wrote it, with one amount.
    /// </summary>
    /// <param name="currency">The alphabetic currency code.</param>
    /// <param name="value">The decimal text of the amount.</param>
    /// <returns>The refund wire.</returns>
    private static BraintreeRefundWire RefundOf(string? currency, string? value)
    {
        return new BraintreeRefundWire("refund-1", "order-1", new BraintreeAmountWire(value, currency));
    }

    /// <summary>
    /// A text that fits the currency reads back to the minor units it was written from.
    /// </summary>
    /// <param name="currency">The currency code.</param>
    /// <param name="text">The decimal text.</param>
    /// <param name="expected">The minor units.</param>
    [Theory]
    [InlineData("USD", "10.50", 1050)]
    [InlineData("USD", "10.5", 1050)]
    [InlineData("USD", "10", 1000)]
    [InlineData("USD", "0.05", 5)]
    [InlineData("JPY", "1500", 1500)]
    public void ToDomain_ExactText_ReadsMinorUnits(string currency, string text, long expected)
    {
        Assert.Equal(expected, BraintreeWireMapper.ToDomain(RefundOf(currency, text)).AmountMinor);
    }

    /// <summary>
    /// Anything that is not a plain, non-negative decimal amount of a known currency is not an amount.
    /// </summary>
    /// <param name="currency">The currency code.</param>
    /// <param name="text">The text.</param>
    [Theory]
    [InlineData("USD", null)]
    [InlineData("USD", "")]
    [InlineData("USD", ".5")]
    [InlineData("USD", "10.")]
    [InlineData("USD", "10.505")]
    [InlineData("USD", "-1.00")]
    [InlineData("USD", "1,50")]
    [InlineData("USD", "1e3")]
    [InlineData("USD", " 1.00")]
    [InlineData("USD", "1.0.0")]
    [InlineData("USD", "99999999999999999999")]
    [InlineData("JPY", "1500.5")]
    [InlineData("XXX", "10.50")]
    [InlineData(null, "10.50")]
    public void ToDomain_NotExact_ReadsNothing(string? currency, string? text)
    {
        Assert.Null(BraintreeWireMapper.ToDomain(RefundOf(currency, text)).AmountMinor);
    }
}
