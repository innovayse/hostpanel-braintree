namespace Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;

/// <summary>
/// The Braintree environment the plugin talks to. Values start at 1.
/// </summary>
internal enum BraintreeMode
{
    /// <summary>
    /// The sandbox, where no real money moves. It is the mode of a plugin nobody has configured yet.
    /// </summary>
    Sandbox = 1,

    /// <summary>
    /// The production environment, where real money moves.
    /// </summary>
    Live = 2,
}
