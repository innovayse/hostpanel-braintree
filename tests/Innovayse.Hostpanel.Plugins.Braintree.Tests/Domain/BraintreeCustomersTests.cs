using Innovayse.Hostpanel.Plugins.Braintree.Domain;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// The details of the payer: cleaned out of what the host knows, and left out when Braintree could refuse them.
/// </summary>
public sealed class BraintreeCustomersTests
{
    /// <summary>
    /// A full name is split at its first space: the first word is the first name, the rest the last name.
    /// </summary>
    /// <param name="name">The full name as the host knows it.</param>
    /// <param name="first">The expected first name.</param>
    /// <param name="last">The expected last name.</param>
    [Theory]
    [InlineData("Ada Lovelace", "Ada", "Lovelace")]
    [InlineData("  Ada   King  Lovelace ", "Ada", "King Lovelace")]
    [InlineData("Ada", "Ada", null)]
    [InlineData("Acme", "Acme", null)]
    public void From_Name_IsSplitAtTheFirstSpace(string name, string first, string? last)
    {
        var details = BraintreeCustomers.From(name, null, null);

        Assert.NotNull(details);
        Assert.Equal(first, details.FirstName);
        Assert.Equal(last, details.LastName);
    }

    /// <summary>
    /// A name made of nothing, or of control characters only, is no name.
    /// </summary>
    /// <param name="name">The name.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void From_NameWithNothingToShow_GivesNoDetails(string? name)
    {
        Assert.Null(BraintreeCustomers.From(name, null, null));
    }

    /// <summary>
    /// A name past the limit is cut to it, and a surrogate pair is never split by the cut.
    /// </summary>
    [Fact]
    public void From_NameOverTheLimit_IsCutWithoutSplittingASurrogatePair()
    {
        var name = new string('a', BraintreeCustomers.MaxNameLength - 1) + "\U0001F600" + " Last";

        var details = BraintreeCustomers.From(name, null, null);

        Assert.NotNull(details);
        Assert.Equal(BraintreeCustomers.MaxNameLength - 1, details.FirstName!.Length);
        Assert.Equal("Last", details.LastName);
    }

    /// <summary>
    /// A plain e-mail address is kept, trimmed.
    /// </summary>
    [Fact]
    public void From_PlainEmail_IsKeptTrimmed()
    {
        var details = BraintreeCustomers.From(null, "  ada@example.com ", null);

        Assert.NotNull(details);
        Assert.Equal("ada@example.com", details.Email);
    }

    /// <summary>
    /// Text that is not a plain address, or is one with a display name, is dropped.
    /// </summary>
    /// <param name="email">The text.</param>
    [Theory]
    [InlineData("not an address")]
    [InlineData("Ada <ada@example.com>")]
    [InlineData("ada@")]
    [InlineData("")]
    public void From_EmailThatIsNotPlain_IsDropped(string email)
    {
        Assert.Null(BraintreeCustomers.From(null, email, null));
    }

    /// <summary>
    /// A phone number of digits and the usual separators is kept.
    /// </summary>
    /// <param name="phone">The number.</param>
    [Theory]
    [InlineData("+1 (555) 010-1234")]
    [InlineData("555.010.1234")]
    public void From_PhoneOfDigitsAndSeparators_IsKept(string phone)
    {
        var details = BraintreeCustomers.From(null, null, phone);

        Assert.NotNull(details);
        Assert.Equal(phone, details.PhoneNumber);
    }

    /// <summary>
    /// A number with letters, too few digits or too many is dropped.
    /// </summary>
    /// <param name="phone">The number.</param>
    [Theory]
    [InlineData("call me")]
    [InlineData("12 34")]
    [InlineData("1234567890123456")]
    [InlineData("555 010 1234 ext 5")]
    public void From_PhoneThatIsNotANumber_IsDropped(string phone)
    {
        Assert.Null(BraintreeCustomers.From(null, null, phone));
    }

    /// <summary>
    /// A value that is dropped leaves the others in place.
    /// </summary>
    [Fact]
    public void From_OneBadValue_KeepsTheGoodOnes()
    {
        var details = BraintreeCustomers.From("Ada Lovelace", "bad", "call me");

        Assert.NotNull(details);
        Assert.Equal("Ada", details.FirstName);
        Assert.Null(details.Email);
        Assert.Null(details.PhoneNumber);
    }
}
