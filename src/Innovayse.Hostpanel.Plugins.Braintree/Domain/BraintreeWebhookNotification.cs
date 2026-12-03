namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// The part of a verified webhook notification the plugin acts on.
/// </summary>
/// <param name="Kind">The notification kind, such as <c>transaction_settled</c>.</param>
/// <param name="OrderId">
/// The order id of the transaction the notification is about, or <see langword="null"/> when it names none.
/// </param>
internal sealed record BraintreeWebhookNotification(string Kind, string? OrderId);
