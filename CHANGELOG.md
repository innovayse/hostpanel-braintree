# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.5.0]

### Changed

- Built on Hostpanel.Sdk 3.19.0; minHostVersion 0.12.0.

## [1.4.0]

### Added

- A webhook route, `POST /webhook` under the plugin's callback routes. The `bt_signature` is verified over the `bt_payload` with the configured keys, the way Braintree's server libraries do (HMAC-SHA1 keyed with the SHA-1 of the private key, compared in constant time), before the payload is decoded; a wrong signature is refused with `403`. The payload is read with an XML reader that refuses document type declarations and external entities. A verified notification about a payment of this plugin only asks the host to read that payment again through `IPluginHostPaymentApi.RequestOrderReadAsync` (SDK 3.11.0); it never marks a payment paid, so a repeated notification only causes another read.
- The operator guide `docs/payments/braintree.md`, which states that the plugin has not yet been tested against the Braintree sandbox.

### Fixed

- `minHostVersion` is now 0.9.0. Hostpanel 0.8.0 ships `Hostpanel.Sdk` 3.10.0, not 3.11.0; the first host release with an SDK of at least 3.11.0 is 0.9.0 (SDK 3.13.0), so on 0.8.0 the plugin would fail to load.

## [1.3.0]

### Added

- A refund reads the transaction by the id the plugin reported when the payment was paid (`RefundInstruction.TransactionId`, from the SDK 3.11.0), with a Braintree `node` lookup, so it no longer depends on the transaction search, which can lag behind the charge. The transaction must still carry the reference of the payment as its order id, so a wrong id can never refund another payment. A host that holds no transaction id for a payment still gets the search by order id.
- The charge carries what the host knows about the payer as `customerDetails`: the first and last name (the name is split at its first space, and a company name becomes a first name), the e-mail address and the phone number. A value Braintree could refuse, such as an address that is not a plain address or a phone number with letters in it, is left out, so a charge never fails over information that only helps. The values are kept with the pending payment in the plugin's store, and a payment kept by an earlier version is charged without them.
- The charge carries the lines of the invoice as `lineItems` when every line is a whole number of units of a price above zero, there are at most 50 of them, and they add up to the amount charged. Otherwise all of them are left out and the charge goes on. A name is cut to the 35 characters Braintree keeps.

### Not changed

- The checkout page address is still built from the return address of the host. The base address of the callback routes, which the SDK 3.11.0 offers on the payment instruction, is not used yet, because no host release fills it.
- The billing country is not sent, because the GraphQL `TransactionInput` has no billing address, and the payer details are not given to 3-D Secure, because the Drop-in documentation does not confirm the members that would carry them.

## [1.2.0]

### Changed

- `minHostVersion` is now 0.8.0, the first host release that ships `Hostpanel.Sdk` 3.11.0. The plugin uses `PluginMoney` from the SDK, and it no longer overrides the old `RefundAsync(string, long, CancellationToken)`, which only the SDK 3.11.0 gives a default body. On a host with an older SDK that member is abstract, so the plugin would fail to load.
- The plugin is built on `Hostpanel.Sdk` 3.11.0.
- The decimal text of an amount is written and read by the SDK's `PluginMoney`. The plugin's own amount conversion and the number of decimals kept on each currency are gone, because the SDK knows the minor unit of every currency. An amount is still read as unknown when it is not an exact, non-negative amount of a known currency. A text with more decimals than the currency, such as `1500.00` for the yen, is now read when the extra digits are zeros.
- The overload of `RefundAsync` that carries no refund id is no longer overridden. The SDK's default refuses it with `NotSupportedException`, so the refusal kind `RefundIdRequired` is removed. The behaviour for the host is the same: that overload is still refused and sends nothing.

## [1.1.0]

The version in `plugin.json` and the project is 1.1.0. The plugin is still built against `Hostpanel.Sdk` 3.7.0.

### Added

- 3-D Secure in Drop-in, behind the new `three_d_secure` setting. The page passes the invoice amount to Drop-in, which
  asks the payer's bank to confirm the card. It is off until turned on, because the feature must be enabled in the
  Braintree control panel first.
- PayPal and Google Pay in Drop-in, behind the new `paypal`, `google_pay` and `google_pay_merchant_id` settings. The
  Google Pay script is loaded only when Google Pay is on, and the manifest lists the origins of both wallets.
- Device data for the fraud tools, behind the new `device_data` setting. Drop-in collects it, the page brings it back
  next to the nonce, and the charge sends it as `deviceData`. A value of an unexpected shape is dropped and the charge
  goes on.
- A statement descriptor, through the new `descriptor_name` setting, sent with every charge. A name Braintree would not
  accept is refused when a payment is created.
- The Drop-in locale follows the language of the host for English and Russian.
- A refund of the whole charge of a transaction that has not settled is now made with `reverseTransaction`, which voids
  it, so refunding a same day charge works. A part of such a charge still waits for settlement. A retry that finds the
  transaction already voided answers it and sends nothing.
- `IPluginStatus`: the Test Connection button pings Braintree with the saved keys and reports a wrong key or a key of the
  other environment as unavailable.
- `IPaymentCancelPlugin`: a cancelled invoice is taken off the checkout page at once instead of staying payable for 24
  hours. A payment that has a transaction, or is being charged, is not cancelled.

### Changed

- The checkout page texts moved from the code into the `locales` of `plugin.json`, which is now also embedded in the
  assembly, so the page and the admin screens read the same texts. The labels of the mode select are locale keys too.
- The Drop-in version and its script addresses are written once, in `BraintreeDropIn`, and a test pins the version.
  The README says how to bump it.
- `RefundAsync(string, long, CancellationToken)`, which carried no refund id and so could not be repeated safely, now
  refuses with a typed failure. The host calls the overload that carries the refund id.
- `rules/plugin.md` states that the manifest `sdkVersion` is the manifest format version the host accepts and not the
  version of the SDK package.

## [1.0.0]

The first release; the version in `plugin.json` and the project is 1.0.0, and the release tag is `v1.0.0`.

### Added

- Braintree payment gateway plugin published by Innovayse, built against `Hostpanel.Sdk` 3.7.0, manifest version 2, for host 0.5.0 or later.
- Card payments through the Braintree GraphQL API and Drop-in as a browser step: the plugin serves a checkout page as a
  callback route, the payer completes the card form there, and `IPaymentReturnPlugin.CompleteAsync` charges the returned
  payment method nonce once with `chargePaymentMethod`.
- A status read by the reference the plugin kept on the transaction. A payment is paid only when the transaction carries
  the reference, an id, a known currency and an amount that reads exactly and is above zero.
- Full and partial refunds of a settled transaction that are never sent twice: the host's refund id is kept as the order
  id of the refund and looked for before anything is sent.
- Status words and error classes are read by exact name from tables, a refusal of the payer's nonce is read only from the
  documented codes, and an unknown outcome throws a typed failure without an inner exception.
- The plugin icon, the cover and the screenshots show the official Braintree logo, unaltered. `BrandAssetsTests` pins its
  path data.
