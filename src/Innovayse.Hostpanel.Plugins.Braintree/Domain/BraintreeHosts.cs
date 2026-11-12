using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// The addresses of the Braintree GraphQL API. They are fixed in code and never read from a setting or from an answer,
/// so a credential can only be sent to Braintree.
/// </summary>
internal static class BraintreeHosts
{
    /// <summary>
    /// The address of the sandbox GraphQL endpoint.
    /// </summary>
    private const string SandboxEndpoint = "https://payments.sandbox.braintree-api.com/graphql";

    /// <summary>
    /// The address of the production GraphQL endpoint.
    /// </summary>
    private const string LiveEndpoint = "https://payments.braintree-api.com/graphql";

    /// <summary>
    /// Gets the GraphQL endpoint of an environment.
    /// </summary>
    /// <param name="mode">The environment.</param>
    /// <returns>The absolute endpoint address.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="mode"/> is not a defined mode.</exception>
    public static Uri GraphQlEndpoint(BraintreeMode mode)
    {
        return mode switch
        {
            BraintreeMode.Sandbox => new Uri(SandboxEndpoint),
            BraintreeMode.Live => new Uri(LiveEndpoint),
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown Braintree mode."),
        };
    }
}
