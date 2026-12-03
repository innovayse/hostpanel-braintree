# Hostpanel Braintree plugin

[Hostpanel](https://github.com/innovayse/hostpanel) |
[Documentation](https://hostpanel.innovayse.com/docs/) |
[Payment gateway guide](https://hostpanel.innovayse.com/docs/payments/gateways) |
[Discord](https://discord.gg/NfqTkyTgD)

A payment gateway plugin for [Hostpanel](https://github.com/innovayse/hostpanel), owned and published by Innovayse.
Clients pay an invoice by card, and by PayPal or Google Pay when those are turned on. The form is Braintree's own
Drop-in, shown on a checkout page the plugin serves, and the plugin charges the payment method nonce it produces.

- Plugin id: `braintree`, type `Payment`, manifest version 2, capabilities `endpoints` and `paymentReturn`; it also
  implements `IPaymentCancelPlugin` and `IPluginStatus`, which the host finds by interface.
- SDK: `Hostpanel.Sdk` **3.19.0** from nuget.org, pinned in `Directory.Packages.props`.
- Target: `net8.0`.
- API: Braintree GraphQL API (`Braintree-Version: 2019-01-01`), authenticated with the public and private key as a Basic
  authorization.
- License: proprietary, all rights reserved by Innovayse (see `LICENSE`).

## Host requirement

The plugin needs Hostpanel **0.12.0** or later (`minHostVersion`), the first release that ships `Hostpanel.Sdk` 3.19.0, which the
plugin uses for amounts. It also needs what 0.5.0 added: the browser step, HTML
callback replies served under a content security policy that allows the plugin's `externalOrigins` inside a sandbox
without the same origin, and the return parameters passed to `CompleteAsync`. Hosts before 0.5.0 do not have them. The
host also gives the plugin an advanced store; the plugin refuses to start without one. This release is not tagged.

## How a payment runs

1. **Start.** `CreatePaymentAsync` keeps the amount and the return address in the plugin's store for 24 hours and answers
   a browser step: `PaymentSessionKind.BrowserStep` with the address of the checkout page. The gateway order id is the
   reference of the payment: the order number (cut to 64 characters, with characters outside letters, digits, `-` and
   `_` replaced by `-`), a dot and 22 random characters. The random part makes the checkout page of a payment
   unguessable, so the reference is never logged. Nothing is sent to Braintree at this point. `CancelPaymentAsync`
   forgets the kept payment, so a cancelled invoice cannot be paid on an old page; it refuses a payment that already has
   a transaction or is being charged, and a repeat answers `AlreadyCancelled`.
2. **Checkout page.** `GET /api/plugins/braintree/callback/checkout?order=<reference>` makes a client token for the
   visit and answers the page. Braintree's Drop-in script (a pinned version) mounts the card form. When the payer
   submits, the browser goes back to the host's return address with `payment_method_nonce=<nonce>` in the query, and
   `device_data=<text>` when the device data is collected. The options handed to Drop-in (3-D Secure with the invoice
   amount, PayPal, Google Pay, the data collector and the locale) are built from the settings and the kept payment,
   written by the JSON serializer into one encoded attribute that the fixed script reads. The texts of the page are the
   `checkout.*` keys of the `locales` in `plugin.json`, which is embedded in the assembly. The route moves no money and
   decides nothing; an unknown, expired or malformed reference is always the same 404.
3. **Complete.** The host calls `CompleteAsync` with the return parameters. It first looks for a transaction that
   already carries the reference and, if there is one, answers its status and charges nothing. Otherwise it takes a
   two minute claim on the reference in the store (`SetIfAbsentAsync`), so two tabs with two nonces never charge twice,
   and the call that does not get the claim answers `Pending`. With the claim it looks once more, then charges the
   nonce with `chargePaymentMethod` for the amount it kept itself, with the reference as the order id. The nonce comes
   from the payer's browser and is never trusted for an amount or an order. The charge also carries the descriptor name
   of the settings and the device data of the payer when there is one of a plausible shape. It also carries the payer's
   name, e-mail address and phone number as `customerDetails`, and the invoice lines as `lineItems`, both kept with the
   payment when it was created and each sent only when it is in a shape Braintree accepts (the lines also only when they
   add up to the amount). A transaction charged for another amount
   or currency than the kept one stays `Pending` with a warning. A nonce Braintree documents as unusable (already
   used, unknown or expired) does not decline the payment, because an earlier attempt may have moved the money and the
   search can lag: it answers the transaction if there is one and `Pending` otherwise. Any other failure throws.
4. **Status.** `GetStatusAsync` searches for the transaction by its order id. None yet is `Pending` with the word
   `notCharged`. A transaction is `Paid` only when it carries exactly the reference as its order id, has an id, a known
   currency and an amount that reads exactly and is above zero; the host receives that amount and currency to compare
   with the invoice.
5. **Refund.** The transaction is read by the id the plugin reported when the payment was paid, which the host gives
   back as `RefundInstruction.TransactionId`; the read is a `node` lookup and not a search, so it does not lag. It must
   carry the reference of the payment as its order id, or the refund is refused. A payment for which the host holds
   no transaction id is found by searching for its order id instead.
   The host's refund id is kept at Braintree as the order id of the refund. A retry first looks for a refund
   of the transaction that carries that id and answers it, so a refund is never sent twice; only that id decides,
   and the amounts already refunded only bound the total. The whole charge of a transaction that has not settled
   (`AUTHORIZED`, `SUBMITTED_FOR_SETTLEMENT`, `SETTLEMENT_PENDING`) is reversed with `reverseTransaction`, which voids it;
   a retry that finds the transaction `VOIDED` answers its id. A part of an unsettled charge is refused with a clear
   message and waits for settlement, because a void takes the whole charge. The overload of `RefundAsync` that carries no
   refund id is refused, because a repeat of it could not be told from a second refund.
6. **Test Connection.** `GetStatusAsync` of `IPluginStatus` sends the `ping` query with the saved keys. A refusal of the
   keys is unavailable, and so is a setting that is missing or unusable; the detail never holds a key or a vendor body.

| Braintree status | Reported to the host |
|---|---|
| `SUBMITTED_FOR_SETTLEMENT`, `SETTLING`, `SETTLED`, `SETTLEMENT_CONFIRMED` | `Paid` |
| `PROCESSOR_DECLINED`, `GATEWAY_REJECTED`, `FAILED`, `SETTLEMENT_DECLINED`, `AUTHORIZATION_EXPIRED`, `VOIDED` | `Declined` |
| `AUTHORIZING`, `AUTHORIZED`, `SETTLEMENT_PENDING` (it can still fail), any other word | `Pending` |

Words are read by exact name from tables in `BraintreeWire`, never from an enum name, and the host is given only the
documented word or `unknown`.

A webhook at `/api/plugins/braintree/callback/webhook` (POST) is optional. Its `bt_signature` is verified over the
`bt_payload` with the configured keys before the payload is read, and a notification with a wrong signature is refused
with `403`. A verified notification about a payment of this plugin only asks the host to read that payment again
(`IPluginHostPaymentApi.RequestOrderReadAsync`); it never marks a payment paid, so a repeated notification is harmless.
See `docs/payments/braintree.md`.

## Settings

Configured on the Integrations page after installing the plugin.

| Key | Type | Required | Meaning |
|---|---|---|---|
| `mode` | select: `sandbox`, `live` | yes | Which environment is used. An empty value means the sandbox, and any other value is refused, so a typo cannot reach live money. |
| `currency` | select (20 currencies) | yes | The one currency the plugin charges in. It must be the currency of the merchant account. |
| `public_key` | text | yes | The public key of the API keys page of the Braintree control panel. |
| `private_key` | secret | yes | The private key. Stored encrypted by the host and never logged. |
| `merchant_account_id` | text | no | The merchant account the payments go to; empty means the default one. |
| `three_d_secure` | boolean | no | Off by default. Asks Drop-in for a 3-D Secure check with the invoice amount; turn it on in the Braintree control panel first. |
| `paypal` | boolean | no | Off by default. Offers PayPal in Drop-in (the one time `checkout` flow). |
| `google_pay` | boolean | no | Off by default. Offers Google Pay in Drop-in and loads the Google Pay script. |
| `google_pay_merchant_id` | text | no | The Google merchant id; Google asks for it in the live environment only. |
| `device_data` | boolean | no | Off by default. Collects the payer's device data for the fraud tools and sends it with the charge. |
| `descriptor_name` | text | no | The statement descriptor name, a company part, a star and a product part, 22 characters at most; empty means the one of the account. |

Failures carry a typed kind and never an inner exception, a key, a nonce, a reference or a response body. A call has a
30 second deadline for the answer and again for its body, the body is read only up to 256 KiB, and an answer from
another host than the Braintree endpoint is refused. Braintree error classes are read from the documented list only;
an error of any other class is an unknown outcome and throws.

## Assumptions to verify in the sandbox

These follow Braintree's published GraphQL documentation and the SDK documentation, and have not been run against
Braintree from this repository, because the tests never reach the network:

- The checkout page is served from the origin of the return address the host gives, at
  `/api/plugins/braintree/callback/checkout`. If the API of the host lives on another origin than its return address,
  the address in `BraintreeRoutes` needs a setting.
- The host passes the query parameter `payment_method_nonce` through to `CompleteAsync`.
- The page works inside the host's sandbox without the same origin, with the inline script and the origins listed
  under `externalOrigins` (the Drop-in script, its assets, the API and the client analytics, live and sandbox).
- The transaction search accepts `orderId: { is: ... }` and finds a transaction shortly after it was made; `Transaction`
  has `orderId` and `refunds { id orderId amount }`; a refund accepts an `orderId`.
- The legacy codes `91564` (nonce already used) and `91565` (nonce unknown or expired) mean a nonce that cannot be
  charged, and `legacyCode` is a string.
- A sale made with `chargePaymentMethod` is captured at once, so it reports `SUBMITTED_FOR_SETTLEMENT` and later
  settles.
- An amount is written with exactly the currency's number of decimals (`JPY` with none).
- The Drop-in script version in `BraintreeDropIn.Version` is a released one, and the page works without an integrity
  hash, which Braintree does not publish.
- The Drop-in options `threeDSecure`, `paypal`, `googlePay`, `dataCollector` and `locale` have the shape the
  documentation of Drop-in 1.x gives, the Google Pay script is needed on the page, and the origins listed for PayPal and
  Google Pay are all the wallets need.
- `chargePaymentMethod` accepts `transaction.deviceData` and `transaction.descriptor.name`, and
  `reverseTransaction` takes `transactionId` and answers the transaction in `reversal`.
- The `ping` query answers `pong` for keys that work and an authentication error for keys that do not.
- A transaction in `SETTLEMENT_PENDING` can be voided.
- The `node(id:)` query answers a `Transaction` for the `id` that `chargePaymentMethod` returned, with the same fields
  as the search, and an id of another kind of object answers an object without them.
- `chargePaymentMethod` accepts `transaction.customerDetails` (`firstName`, `lastName`, `email`, `phoneNumber`) and
  `transaction.lineItems` (`name`, `kind` as `DEBIT`, `quantity`, `unitAmount`, `totalAmount`), and does not refuse a
  phone number of 5 to 15 digits with the usual separators.
- The name of a line is limited to 35 characters for a card payment (PayPal allows more), and the plugin sends card
  payments only.
- The saved method of a payment is not used: the plugin implements no stored credentials.

## Bumping the Drop-in version

The version lives in one constant, `BraintreeDropIn.Version`, which builds the script address the page loads. To move it,
read the release notes of the new Drop-in version, change the constant, update the pin in `BraintreeDropInTests`, run a
sandbox payment of every method the settings turn on (card, 3-D Secure, PayPal, Google Pay), and record the move in
`CHANGELOG.md`. The origin the manifest lists comes from the same constant, so it follows by itself.

## Not covered yet

Stored payment methods (a vault, `createCustomer`, `vaultPaymentMethod` and `IStoredCredentialPlugin`), a merchant
account per currency (the payment instruction carries no currency), disputes, bank debit and other local methods, the
nonce as a posted field and the callback base address (`PaymentInstruction.CallbackBaseUrl`, until a host release fills
it) wait for a sandbox account or for a change of the host, and are tracked in the plugin's issue. The billing country
and the payer details for 3-D Secure are not sent: the GraphQL transaction input has no billing address and Drop-in's
documentation does not confirm the members for the e-mail address.

## Marketplace listing

The cover and three screenshots are in `screenshots/` (1600 by 1000, WebP) and ship in the package; their editable SVG
sources are in `design/`. Only generic example data is shown.

## Brand assets

The plugin icon, the cover and the screenshots show the official Braintree logo, unaltered: the lockup of the PayPal
mark and the Braintree wordmark that PayPal publishes for Braintree on its asset host
(`https://www.paypalobjects.com/paypal-ui/logos/svg/braintree-pp-color.svg`, the logo the Braintree developer
documentation shows). The icon is that file with only `role="img"` and a `<title>` added to the root. The design sources
in `design/` use its path data character for character inside a group whose `transform` only sets position and size,
and the cover and the screenshots are rendered from them at 1600 by 1000. `BrandAssetsTests` pins the path data. The
Braintree brand page itself refuses automated requests, so the logo was taken from the file above. The Braintree and
PayPal names and logos belong to PayPal and are used here only to identify the service this plugin connects to; they are
not licensed under this repository's license.

## Development

Rules for changing this repository are in [rules/](rules/README.md). Build and test in a container with the
repository's `.editorconfig`; warnings are errors:

```bash
dotnet build -p:NuGetAudit=false
dotnet test --no-build
```

Releases are made only by a maintainer, as described in [rules/plugin.md](rules/plugin.md).
