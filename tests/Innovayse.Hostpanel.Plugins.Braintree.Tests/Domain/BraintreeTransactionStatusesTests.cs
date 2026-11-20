using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Domain;

/// <summary>
/// What each transaction status means for a payment.
/// </summary>
public sealed class BraintreeTransactionStatusesTests
{
    /// <summary>
    /// Every defined status has a verdict, and the verdicts are the documented ones.
    /// </summary>
    /// <param name="statusName">The name of the status.</param>
    /// <param name="expectedName">The name of the verdict.</param>
    [Theory]
    [InlineData(nameof(BraintreeTransactionStatus.SubmittedForSettlement), nameof(BraintreeVerdict.Paid))]
    [InlineData(nameof(BraintreeTransactionStatus.Settling), nameof(BraintreeVerdict.Paid))]
    [InlineData(nameof(BraintreeTransactionStatus.Settled), nameof(BraintreeVerdict.Paid))]
    [InlineData(nameof(BraintreeTransactionStatus.SettlementConfirmed), nameof(BraintreeVerdict.Paid))]
    [InlineData(nameof(BraintreeTransactionStatus.ProcessorDeclined), nameof(BraintreeVerdict.Declined))]
    [InlineData(nameof(BraintreeTransactionStatus.GatewayRejected), nameof(BraintreeVerdict.Declined))]
    [InlineData(nameof(BraintreeTransactionStatus.Failed), nameof(BraintreeVerdict.Declined))]
    [InlineData(nameof(BraintreeTransactionStatus.SettlementDeclined), nameof(BraintreeVerdict.Declined))]
    [InlineData(nameof(BraintreeTransactionStatus.AuthorizationExpired), nameof(BraintreeVerdict.Declined))]
    [InlineData(nameof(BraintreeTransactionStatus.Voided), nameof(BraintreeVerdict.Declined))]
    [InlineData(nameof(BraintreeTransactionStatus.SettlementPending), nameof(BraintreeVerdict.Pending))]
    [InlineData(nameof(BraintreeTransactionStatus.Authorizing), nameof(BraintreeVerdict.Pending))]
    [InlineData(nameof(BraintreeTransactionStatus.Authorized), nameof(BraintreeVerdict.Pending))]
    [InlineData(nameof(BraintreeTransactionStatus.Unknown), nameof(BraintreeVerdict.Pending))]
    public void VerdictOf_Status_IsTheDocumentedOne(string statusName, string expectedName)
    {
        var status = Enum.Parse<BraintreeTransactionStatus>(statusName);

        Assert.Equal(Enum.Parse<BraintreeVerdict>(expectedName), BraintreeTransactionStatuses.VerdictOf(status));
    }

    /// <summary>
    /// Every defined status has a verdict, so no status falls through the table.
    /// </summary>
    [Fact]
    public void VerdictOf_EveryDefinedStatus_HasAVerdict()
    {
        foreach (var status in Enum.GetValues<BraintreeTransactionStatus>())
        {
            Assert.True(Enum.IsDefined(BraintreeTransactionStatuses.VerdictOf(status)));
        }
    }

    /// <summary>
    /// Only a transaction that is settling or settled can be refunded.
    /// </summary>
    [Fact]
    public void IsRefundable_EveryStatus_OnlySettlingOrSettled()
    {
        var refundable = Enum.GetValues<BraintreeTransactionStatus>()
            .Where(BraintreeTransactionStatuses.IsRefundable)
            .Order()
            .ToArray();

        Assert.Equal(
            new[]
            {
                BraintreeTransactionStatus.Settled,
                BraintreeTransactionStatus.SettlementConfirmed,
                BraintreeTransactionStatus.Settling,
            }.Order().ToArray(),
            refundable);
    }

    /// <summary>
    /// A status that is not defined is refused.
    /// </summary>
    [Fact]
    public void VerdictOf_UndefinedStatus_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => BraintreeTransactionStatuses.VerdictOf((BraintreeTransactionStatus)99));
    }

    /// <summary>
    /// Only a transaction that has not settled yet and has not been voided can be reversed.
    /// </summary>
    [Fact]
    public void IsReversible_EveryStatus_OnlyAuthorizedSubmittedOrSettlementPending()
    {
        var reversible = Enum.GetValues<BraintreeTransactionStatus>()
            .Where(BraintreeTransactionStatuses.IsReversible)
            .Order()
            .ToArray();

        Assert.Equal(
            new[]
            {
                BraintreeTransactionStatus.Authorized,
                BraintreeTransactionStatus.SubmittedForSettlement,
                BraintreeTransactionStatus.SettlementPending,
            }.Order().ToArray(),
            reversible);
    }

    /// <summary>
    /// A status is never both refundable and reversible: the two ways back do not overlap.
    /// </summary>
    [Fact]
    public void IsReversible_AndIsRefundable_NeverHoldForTheSameStatus()
    {
        Assert.All(
            Enum.GetValues<BraintreeTransactionStatus>(),
            status => Assert.False(
                BraintreeTransactionStatuses.IsReversible(status)
                && BraintreeTransactionStatuses.IsRefundable(status)));
    }
}
