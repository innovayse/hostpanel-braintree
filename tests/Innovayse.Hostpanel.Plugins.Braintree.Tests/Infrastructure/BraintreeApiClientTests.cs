using System.Net;
using System.Text;
using System.Text.Json;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure;
using Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Braintree.Tests.Support;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.Braintree.Tests.Infrastructure;

/// <summary>
/// The API client: what it sends, what it reads and what a failure reveals.
/// </summary>
public sealed class BraintreeApiClientTests
{
    /// <summary>
    /// The dollar, which the charge tests use.
    /// </summary>
    private static readonly BraintreeCurrency Dollar = new("USD", "840");

    /// <summary>
    /// The fake Braintree the client under test talks to.
    /// </summary>
    private readonly FakeHttpMessageHandler _handler = new();

    /// <summary>
    /// The clock every deadline of the client runs on.
    /// </summary>
    private readonly FakeTimeProvider _clock = new();

    /// <summary>
    /// The logger the client writes to.
    /// </summary>
    private readonly CapturingLogger<BraintreeApiClient> _logger = new();

    /// <summary>
    /// Builds the client under test.
    /// </summary>
    /// <param name="mode">The mode to call.</param>
    /// <param name="merchantAccountId">The merchant account id, or <see langword="null"/>.</param>
    /// <param name="descriptorName">The statement descriptor name, or <see langword="null"/>.</param>
    /// <returns>The client.</returns>
    private BraintreeApiClient Client(
        BraintreeMode mode = BraintreeMode.Sandbox, string? merchantAccountId = null, string? descriptorName = null)
    {
        var options = new BraintreeClientOptions(
            mode, GatewayHarness.PublicKey, GatewayHarness.PrivateKey, merchantAccountId, descriptorName);
        return new BraintreeApiClient(new HttpClient(_handler), options, _logger, _clock);
    }

    /// <summary>
    /// A call goes to the endpoint of the mode, with the keys as a Basic authorization and the API version header.
    /// </summary>
    [Fact]
    public async Task Request_TheCall_GoesToTheModeEndpointWithBasicAuthorizationAndTheVersion()
    {
        _handler.Reply(BraintreeSamples.CreateClientToken, HttpStatusCode.OK, BraintreeSamples.ClientToken());

        await Client().CreateClientTokenAsync(CancellationToken.None);

        var request = Assert.Single(_handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("payments.sandbox.braintree-api.com", request.Host);
        Assert.Equal("/graphql", request.Path);
        var expected = Convert.ToBase64String(
            Encoding.UTF8.GetBytes(GatewayHarness.PublicKey + ":" + GatewayHarness.PrivateKey));
        Assert.Equal("Basic " + expected, request.Headers["Authorization"]);
        Assert.Equal("2019-01-01", request.Headers["Braintree-Version"]);
        Assert.DoesNotContain(GatewayHarness.PrivateKey, request.Body, StringComparison.Ordinal);
    }

    /// <summary>
    /// The lookup by id sends the id as a variable of a node query, and reads the transaction in the answer.
    /// </summary>
    [Fact]
    public async Task GetTransaction_KnownId_SendsTheNodeQueryAndReadsTheTransaction()
    {
        _handler.Reply(
            BraintreeSamples.GetTransaction,
            HttpStatusCode.OK,
            BraintreeSamples.Node(BraintreeSamples.Transaction("order-1.0000000000000000000000")));

        var transaction = await Client().GetTransactionAsync("awkward\") { evil } #", CancellationToken.None);

        Assert.NotNull(transaction);
        Assert.Equal("tx-0001", transaction.Id);
        Assert.Equal(1000, transaction.AmountMinor);
        var request = Assert.Single(_handler.Requests);
        using var body = JsonDocument.Parse(request.Body);
        var query = body.RootElement.GetProperty("query").GetString();
        Assert.Contains("node(id: $id) { ... on Transaction {", query, StringComparison.Ordinal);
        Assert.DoesNotContain("evil", query, StringComparison.Ordinal);
        Assert.Equal("awkward\") { evil } #", body.RootElement.GetProperty("variables").GetProperty("id").GetString());
    }

    /// <summary>
    /// An id no object has is no transaction, not a failure.
    /// </summary>
    [Fact]
    public async Task GetTransaction_UnknownId_AnswersNull()
    {
        _handler.Reply(BraintreeSamples.GetTransaction, HttpStatusCode.OK, BraintreeSamples.Node(null));

        Assert.Null(await Client().GetTransactionAsync("unknown", CancellationToken.None));
    }

    /// <summary>
    /// An id of another kind of object answers an object with no fields, which is an unreadable answer.
    /// </summary>
    [Fact]
    public async Task GetTransaction_ObjectOfAnotherKind_IsAnUnreadableAnswer()
    {
        _handler.Reply(BraintreeSamples.GetTransaction, HttpStatusCode.OK, BraintreeSamples.Node(new { }));

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => Client().GetTransactionAsync("customer-id", CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.UnreadableAnswer, failure.Kind);
    }

    /// <summary>
    /// Live mode calls the production endpoint.
    /// </summary>
    [Fact]
    public async Task Request_LiveMode_GoesToTheProductionEndpoint()
    {
        _handler.Reply(BraintreeSamples.CreateClientToken, HttpStatusCode.OK, BraintreeSamples.ClientToken());

        await Client(BraintreeMode.Live).CreateClientTokenAsync(CancellationToken.None);

        Assert.Equal("payments.braintree-api.com", Assert.Single(_handler.Requests).Host);
    }

    /// <summary>
    /// The merchant account is sent as a variable when it is set, and left out when it is not.
    /// </summary>
    [Fact]
    public async Task Request_MerchantAccount_IsSentOnlyWhenSet()
    {
        _handler.Reply(BraintreeSamples.CreateClientToken, HttpStatusCode.OK, BraintreeSamples.ClientToken());

        await Client(merchantAccountId: "acme_usd").CreateClientTokenAsync(CancellationToken.None);
        await Client().CreateClientTokenAsync(CancellationToken.None);

        Assert.Contains("\"merchantAccountId\":\"acme_usd\"", _handler.Requests[0].Body, StringComparison.Ordinal);
        Assert.DoesNotContain("merchantAccountId", _handler.Requests[1].Body, StringComparison.Ordinal);
    }

    /// <summary>
    /// Values travel as variables: the text of the operation never holds a value.
    /// </summary>
    [Fact]
    public async Task Request_AChargeWithAnAwkwardReference_KeepsItOutOfTheQueryText()
    {
        _handler.Reply(BraintreeSamples.ChargePaymentMethod, HttpStatusCode.OK, BraintreeSamples.Error("INTERNAL"));
        var awkward = "x\") { evil } #";

        await Assert.ThrowsAsync<BraintreeApiException>(
            () => Client().ChargeAsync(Charge(awkward), CancellationToken.None));

        using var body = JsonDocument.Parse(Assert.Single(_handler.Requests).Body);
        Assert.DoesNotContain(awkward, body.RootElement.GetProperty("query").GetString(), StringComparison.Ordinal);
        Assert.Equal(
            awkward,
            body.RootElement.GetProperty("variables").GetProperty("input").GetProperty("transaction")
                .GetProperty("orderId").GetString());
    }

    /// <summary>
    /// A client token call that answers no token is a typed failure.
    /// </summary>
    [Fact]
    public async Task CreateClientToken_NoToken_IsATypedFailure()
    {
        _handler.Reply(
            BraintreeSamples.CreateClientToken, HttpStatusCode.OK, BraintreeSamples.ClientToken(string.Empty));

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => Client().CreateClientTokenAsync(CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.ClientTokenNotUsable, failure.Kind);
    }

    /// <summary>
    /// Every documented error class is a typed failure of its own kind, and the code is kept only when it is a token.
    /// </summary>
    /// <param name="errorClass">The class word.</param>
    /// <param name="expectedName">The name of the kind.</param>
    [Theory]
    [InlineData("AUTHENTICATION", nameof(BraintreeFailureKind.Unauthenticated))]
    [InlineData("AUTHORIZATION", nameof(BraintreeFailureKind.Forbidden))]
    [InlineData("NOT_FOUND", nameof(BraintreeFailureKind.NotFound))]
    [InlineData("VALIDATION", nameof(BraintreeFailureKind.Rejected))]
    [InlineData("RESOURCE_LIMIT", nameof(BraintreeFailureKind.RateLimited))]
    [InlineData("INTERNAL", nameof(BraintreeFailureKind.ServerError))]
    [InlineData("SERVICE_AVAILABILITY", nameof(BraintreeFailureKind.ServerError))]
    [InlineData("UNSUPPORTED_CLIENT", nameof(BraintreeFailureKind.NotSupported))]
    [InlineData("NOT_IMPLEMENTED", nameof(BraintreeFailureKind.NotSupported))]
    [InlineData("SOMETHING_NEW", nameof(BraintreeFailureKind.UnknownError))]
    public async Task Failure_ErrorClass_IsATypedKindAndNeverTheMessage(
        string errorClass, string expectedName)
    {
        _handler.Reply(
            BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Error(errorClass, "<b>1</b>"));

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => Client().FindTransactionAsync("ref", CancellationToken.None));

        Assert.Equal(Enum.Parse<BraintreeFailureKind>(expectedName), failure.Kind);
        Assert.Null(failure.ErrorCode);
        Assert.Null(failure.InnerException);
        Assert.DoesNotContain(GatewayHarness.PrivateKey, failure.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(
            GatewayHarness.PrivateKey,
            string.Join('\n', _logger.Entries.Select(e => e.Message)),
            StringComparison.Ordinal);
    }

    /// <summary>
    /// The legacy code of an error is kept when it is a token.
    /// </summary>
    [Fact]
    public async Task Failure_LegacyCodeThatIsAToken_IsKept()
    {
        _handler.Reply(
            BraintreeSamples.FindTransaction, HttpStatusCode.OK, BraintreeSamples.Error("VALIDATION", "91564"));

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => Client().FindTransactionAsync("ref", CancellationToken.None));

        Assert.Equal("91564", failure.ErrorCode);
    }

    /// <summary>
    /// A failure status without a readable body is a typed failure by its status, and 429 and 5xx are told apart.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="expectedName">The name of the kind.</param>
    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, nameof(BraintreeFailureKind.RateLimited))]
    [InlineData(HttpStatusCode.BadGateway, nameof(BraintreeFailureKind.ServerError))]
    [InlineData(HttpStatusCode.Unauthorized, nameof(BraintreeFailureKind.HttpStatus))]
    [InlineData(HttpStatusCode.Found, nameof(BraintreeFailureKind.HttpStatus))]
    public async Task Failure_StatusWithAnUnreadableBody_IsTypedByItsStatus(
        HttpStatusCode status, string expectedName)
    {
        _handler.Reply(BraintreeSamples.FindTransaction, status, "<html>nope</html>");

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => Client().FindTransactionAsync("ref", CancellationToken.None));

        Assert.Equal(Enum.Parse<BraintreeFailureKind>(expectedName), failure.Kind);
        Assert.Equal(status, failure.HttpStatus);
        Assert.Equal(1, _handler.Count(BraintreeSamples.FindTransaction));
    }

    /// <summary>
    /// A success answer that is not the JSON of an answer is unreadable and its parse error is not carried.
    /// </summary>
    [Fact]
    public async Task Failure_SuccessWithABodyThatIsNotJson_IsUnreadableWithoutTheParseError()
    {
        _handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, "not json " + GatewayHarness.PrivateKey);

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => Client().FindTransactionAsync("ref", CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.UnreadableAnswer, failure.Kind);
        Assert.Null(failure.InnerException);
        Assert.DoesNotContain(GatewayHarness.PrivateKey, failure.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A broken connection is a typed failure with no inner exception, whatever its text said.
    /// </summary>
    [Fact]
    public async Task Failure_BrokenConnection_HasNoInnerException()
    {
        _handler.Fail(
            BraintreeSamples.FindTransaction, new HttpRequestException("reset by " + GatewayHarness.PrivateKey));

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => Client().FindTransactionAsync("ref", CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.ConnectionFailed, failure.Kind);
        Assert.Null(failure.InnerException);
        Assert.DoesNotContain(GatewayHarness.PrivateKey, failure.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A call that is not answered before its deadline is a timeout, driven by the injected clock.
    /// </summary>
    [Fact]
    public async Task Failure_NoAnswerBeforeTheDeadline_IsATimeout()
    {
        _handler.Hang(BraintreeSamples.FindTransaction);

        var pending = Client().FindTransactionAsync("ref", CancellationToken.None);
        await _handler.WaitForAsync(BraintreeSamples.FindTransaction);
        _clock.Advance(TimeSpan.FromSeconds(31));
        var failure = await Assert.ThrowsAsync<BraintreeApiException>(() => pending);

        Assert.Equal(BraintreeFailureKind.Timeout, failure.Kind);
    }

    /// <summary>
    /// A cancellation the caller asked for stays a cancellation: it is not turned into a timeout.
    /// </summary>
    [Fact]
    public async Task Failure_TheCallerCancels_StaysACancellation()
    {
        _handler.Hang(BraintreeSamples.FindTransaction);
        using var source = new CancellationTokenSource();

        var pending = Client().FindTransactionAsync("ref", source.Token);
        await _handler.WaitForAsync(BraintreeSamples.FindTransaction);
        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
    }

    /// <summary>
    /// An answer that says it came from another host is refused, and what it says is not read.
    /// </summary>
    [Fact]
    public async Task Failure_AnswerFromAnotherHost_IsRefused()
    {
        _handler.ReplyFrom(
            BraintreeSamples.FindTransaction,
            BraintreeSamples.Search(BraintreeSamples.Transaction("ref")),
            new Uri("https://evil.example.com/graphql"));

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => Client().FindTransactionAsync("ref", CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.RedirectedAway, failure.Kind);
    }

    /// <summary>
    /// A redirect is not followed and is not an answer: the status is a failure and nothing is sent again.
    /// </summary>
    [Fact]
    public async Task Failure_ARedirect_IsNotFollowed()
    {
        _handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.TemporaryRedirect, string.Empty);

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => Client().FindTransactionAsync("ref", CancellationToken.None));

        Assert.Equal(HttpStatusCode.TemporaryRedirect, failure.HttpStatus);
        Assert.Single(_handler.Requests);
    }

    /// <summary>
    /// A body over the limit is refused by its declared length without reading it.
    /// </summary>
    [Fact]
    public async Task Failure_DeclaredBodyOverTheLimit_IsUnreadable()
    {
        var content = new StringContent(new string(' ', BraintreeApiClient.MaxResponseBytes + 1), Encoding.UTF8);
        _handler.ReplyWithContent(BraintreeSamples.FindTransaction, HttpStatusCode.OK, content);

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => Client().FindTransactionAsync("ref", CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.UnreadableAnswer, failure.Kind);
    }

    /// <summary>
    /// A search that answers no list is unreadable, and one transaction without a node is too.
    /// </summary>
    [Fact]
    public async Task Find_AnswerWithNoList_IsUnreadable()
    {
        _handler.Reply(BraintreeSamples.FindTransaction, HttpStatusCode.OK, "{\"data\":{\"search\":{}}}");

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => Client().FindTransactionAsync("ref", CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.UnreadableAnswer, failure.Kind);
    }

    /// <summary>
    /// An undocumented member in an answer, and a refund that is not an object, are read around, not trusted.
    /// </summary>
    [Fact]
    public async Task Find_TransactionWithRefundsThatAreNull_ReadsWithoutThem()
    {
        _handler.Reply(
            BraintreeSamples.FindTransaction,
            HttpStatusCode.OK,
            "{\"data\":{\"search\":{\"transactions\":{\"edges\":[{\"node\":{\"id\":\"t\",\"status\":\"SETTLED\","
            + "\"orderId\":\"ref\",\"amount\":{\"value\":\"1.00\",\"currencyIsoCode\":\"USD\"},\"refunds\":[null],"
            + "\"extra\":1}}]}}}}");

        var transaction = await Client().FindTransactionAsync("ref", CancellationToken.None);

        Assert.NotNull(transaction);
        Assert.Empty(transaction.Refunds);
        Assert.Equal(100, transaction.AmountMinor);
    }

    /// <summary>
    /// A charge carries the device data and the descriptor name as variables, never in the text of the operation.
    /// </summary>
    [Fact]
    public async Task Charge_WithDeviceDataAndDescriptor_SendsThemAsVariables()
    {
        _handler.Reply(
            BraintreeSamples.ChargePaymentMethod,
            HttpStatusCode.OK,
            BraintreeSamples.Charged(BraintreeSamples.Transaction("ref-1")));

        await Client(descriptorName: "ACME*HOSTING").ChargeAsync(
            Charge("ref-1", "device-data-0001"), CancellationToken.None);

        using var body = JsonDocument.Parse(Assert.Single(_handler.Requests).Body);
        var transaction = body.RootElement.GetProperty("variables").GetProperty("input").GetProperty("transaction");
        Assert.Equal("device-data-0001", transaction.GetProperty("deviceData").GetString());
        Assert.Equal("ACME*HOSTING", transaction.GetProperty("descriptor").GetProperty("name").GetString());
        var text = body.RootElement.GetProperty("query").GetString();
        Assert.DoesNotContain("device-data-0001", text, StringComparison.Ordinal);
        Assert.DoesNotContain("ACME", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// A charge with no payer details and no lines sends neither member.
    /// </summary>
    [Fact]
    public async Task Charge_WithoutPayerDetailsAndLines_SendsNeitherMember()
    {
        _handler.Reply(
            BraintreeSamples.ChargePaymentMethod,
            HttpStatusCode.OK,
            BraintreeSamples.Charged(BraintreeSamples.Transaction("ref-1")));

        await Client().ChargeAsync(Charge("ref-1"), CancellationToken.None);

        using var body = JsonDocument.Parse(Assert.Single(_handler.Requests).Body);
        var transaction = body.RootElement.GetProperty("variables").GetProperty("input").GetProperty("transaction");
        Assert.False(transaction.TryGetProperty("customerDetails", out _));
        Assert.False(transaction.TryGetProperty("lineItems", out _));
    }

    /// <summary>
    /// The payer details go as variables and only the members that are known are sent.
    /// </summary>
    [Fact]
    public async Task Charge_WithPayerDetails_SendsOnlyTheKnownMembersAsVariables()
    {
        _handler.Reply(
            BraintreeSamples.ChargePaymentMethod,
            HttpStatusCode.OK,
            BraintreeSamples.Charged(BraintreeSamples.Transaction("ref-1")));
        var customer = new BraintreeCustomerDetails("Ada", null, "ada@example.com", null);

        await Client().ChargeAsync(Charge("ref-1", customer: customer), CancellationToken.None);

        using var body = JsonDocument.Parse(Assert.Single(_handler.Requests).Body);
        var transaction = body.RootElement.GetProperty("variables").GetProperty("input").GetProperty("transaction");
        var details = transaction.GetProperty("customerDetails");
        Assert.Equal("Ada", details.GetProperty("firstName").GetString());
        Assert.Equal("ada@example.com", details.GetProperty("email").GetString());
        Assert.False(details.TryGetProperty("lastName", out _));
        Assert.False(details.TryGetProperty("phoneNumber", out _));
        var text = body.RootElement.GetProperty("query").GetString();
        Assert.DoesNotContain("ada@example.com", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The lines are sent as sale line items whose amounts are written in the currency's decimals.
    /// </summary>
    [Fact]
    public async Task Charge_WithLines_SendsThemAsSaleLineItems()
    {
        _handler.Reply(
            BraintreeSamples.ChargePaymentMethod,
            HttpStatusCode.OK,
            BraintreeSamples.Charged(BraintreeSamples.Transaction("ref-1")));
        var lines = new[] { new BraintreeLineItem("Hosting", 3, 250) };

        await Client().ChargeAsync(Charge("ref-1", lines: lines), CancellationToken.None);

        using var body = JsonDocument.Parse(Assert.Single(_handler.Requests).Body);
        var transaction = body.RootElement.GetProperty("variables").GetProperty("input").GetProperty("transaction");
        var item = Assert.Single(transaction.GetProperty("lineItems").EnumerateArray());
        Assert.Equal("Hosting", item.GetProperty("name").GetString());
        Assert.Equal("DEBIT", item.GetProperty("kind").GetString());
        Assert.Equal("3", item.GetProperty("quantity").GetString());
        Assert.Equal("2.50", item.GetProperty("unitAmount").GetString());
        Assert.Equal("7.50", item.GetProperty("totalAmount").GetString());
    }

    /// <summary>
    /// Builds a sale of one dollar for the charge tests.
    /// </summary>
    /// <param name="reference">The reference of the payment.</param>
    /// <param name="deviceData">The device data, or <see langword="null"/> for none.</param>
    /// <param name="customer">The payer details, or <see langword="null"/> for none.</param>
    /// <param name="lines">The lines, or <see langword="null"/> for none.</param>
    /// <returns>The sale.</returns>
    private static BraintreeCharge Charge(
        string reference,
        string? deviceData = null,
        BraintreeCustomerDetails? customer = null,
        IReadOnlyList<BraintreeLineItem>? lines = null)
    {
        return new BraintreeCharge(BraintreeSamples.Nonce, reference, 100, Dollar, deviceData, customer, lines);
    }

    /// <summary>
    /// A reversal sends the transaction id as a variable and answers the id of the reversed transaction.
    /// </summary>
    [Fact]
    public async Task Reverse_ATransaction_SendsTheIdAndAnswersTheReversedTransaction()
    {
        _handler.Reply(BraintreeSamples.ReverseTransaction, HttpStatusCode.OK, BraintreeSamples.Reversed("tx-0009"));

        var id = await Client().ReverseAsync("tx-0009", CancellationToken.None);

        Assert.Equal("tx-0009", id);
        using var body = JsonDocument.Parse(Assert.Single(_handler.Requests).Body);
        Assert.Equal(
            "tx-0009",
            body.RootElement.GetProperty("variables").GetProperty("input").GetProperty("transactionId").GetString());
    }

    /// <summary>
    /// A reversal answered without a transaction is a typed failure.
    /// </summary>
    [Fact]
    public async Task Reverse_NoTransactionInTheAnswer_IsATypedFailure()
    {
        _handler.Reply(BraintreeSamples.ReverseTransaction, HttpStatusCode.OK, BraintreeSamples.NotReversed());

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => Client().ReverseAsync("tx-0009", CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.ReversalNotAccepted, failure.Kind);
    }

    /// <summary>
    /// A ping answered with pong is a working connection.
    /// </summary>
    [Fact]
    public async Task Ping_APong_Completes()
    {
        _handler.Reply(BraintreeSamples.Ping, HttpStatusCode.OK, BraintreeSamples.Pinged());

        await Client().PingAsync(CancellationToken.None);

        Assert.Equal(1, _handler.Count(BraintreeSamples.Ping));
    }

    /// <summary>
    /// A ping answered with anything else is an unreadable answer.
    /// </summary>
    [Fact]
    public async Task Ping_NotAPong_IsAnUnreadableAnswer()
    {
        _handler.Reply(BraintreeSamples.Ping, HttpStatusCode.OK, BraintreeSamples.Pinged("hello"));

        var failure = await Assert.ThrowsAsync<BraintreeApiException>(
            () => Client().PingAsync(CancellationToken.None));

        Assert.Equal(BraintreeFailureKind.UnreadableAnswer, failure.Kind);
    }
}
