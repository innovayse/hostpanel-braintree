using Hostpanel.Sdk.Plugins.Diagnostics;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Braintree.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure.Configuration;

/// <summary>
/// What the API client needs to talk to Braintree. It is a class and not a record on purpose: a record prints every
/// member, and the keys must never reach a log line or a message. Building it checks the shape of the keys, so a client
/// can only be given credentials that can be sent as they are.
/// </summary>
internal sealed class BraintreeClientOptions
{
    /// <summary>
    /// Initializes the options.
    /// </summary>
    /// <param name="mode">The environment the options are for.</param>
    /// <param name="publicKey">The public API key; never written to a log or a message.</param>
    /// <param name="privateKey">The private API key; never written to a log or a message.</param>
    /// <param name="merchantAccountId">The merchant account id, or <see langword="null"/> for the default one.</param>
    /// <param name="descriptorName">
    /// The statement descriptor name of a charge, or <see langword="null"/> for the one of the account.
    /// </param>
    /// <exception cref="BraintreeRefusalException">
    /// A key or the merchant account id holds characters it never has, or the descriptor name is not one Braintree
    /// accepts.
    /// </exception>
    public BraintreeClientOptions(
        BraintreeMode mode,
        string publicKey,
        string privateKey,
        string? merchantAccountId,
        string? descriptorName = null)
    {
        Require(publicKey, BraintreeConfigKeys.PublicKey);
        Require(privateKey, BraintreeConfigKeys.PrivateKey);
        if (merchantAccountId is not null)
        {
            Require(merchantAccountId, BraintreeConfigKeys.MerchantAccountId);
        }

        if (descriptorName is not null && !BraintreeDescriptors.IsWellFormedName(descriptorName))
        {
            throw new BraintreeRefusalException(
                BraintreeFailureKind.SettingInvalid,
                $"Braintree: the '{BraintreeConfigKeys.DescriptorName}' setting is not a descriptor name.");
        }

        Mode = mode;
        PublicKey = publicKey;
        PrivateKey = privateKey;
        MerchantAccountId = merchantAccountId;
        DescriptorName = descriptorName;
    }

    /// <summary>
    /// Gets the environment the options are for.
    /// </summary>
    public BraintreeMode Mode { get; }

    /// <summary>
    /// Gets the public API key; never written to a log or a message.
    /// </summary>
    public string PublicKey { get; }

    /// <summary>
    /// Gets the private API key; never written to a log or a message.
    /// </summary>
    public string PrivateKey { get; }

    /// <summary>
    /// Gets the merchant account id, or <see langword="null"/> for the default merchant account.
    /// </summary>
    public string? MerchantAccountId { get; }

    /// <summary>
    /// Gets the statement descriptor name of a charge, or <see langword="null"/> for the one of the account.
    /// </summary>
    public string? DescriptorName { get; }

    /// <summary>
    /// Describes the options without the keys.
    /// </summary>
    /// <returns>The mode and the masks in place of the keys.</returns>
    public override string ToString()
    {
        return $"BraintreeClientOptions {{ Mode = {Mode}, PublicKey = {SecretMask.Text}, "
            + $"PrivateKey = {SecretMask.Text} }}";
    }

    /// <summary>
    /// Refuses a value that cannot be sent as it is.
    /// </summary>
    /// <param name="value">The key or id.</param>
    /// <param name="setting">The setting the value came from, named in the message.</param>
    /// <exception cref="BraintreeRefusalException">The value holds characters a key or an id never has.</exception>
    private static void Require(string value, string setting)
    {
        // An id is held to the same shape as a key: printable ASCII with no colon, which is safe in a JSON string.
        if (!BraintreeApiKeys.IsWellFormed(value))
        {
            throw new BraintreeRefusalException(
                BraintreeFailureKind.SettingInvalid,
                $"Braintree: the '{setting}' setting holds characters a key or an id never has.");
        }
    }
}
