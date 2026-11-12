# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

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
