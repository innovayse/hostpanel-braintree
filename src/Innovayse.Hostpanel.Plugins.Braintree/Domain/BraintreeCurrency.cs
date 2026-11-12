namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// One currency this plugin charges in.
/// </summary>
/// <param name="Alpha">The alphabetic ISO 4217 code Braintree uses, for example <c>USD</c>.</param>
/// <param name="Numeric">The ISO 4217 numeric code the host uses, for example <c>840</c>.</param>
/// <param name="Exponent">
/// How many decimal places the currency has, which is how many digits Braintree writes after the point of an amount.
/// </param>
internal sealed record BraintreeCurrency(string Alpha, string Numeric, int Exponent);
