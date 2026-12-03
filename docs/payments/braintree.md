---
title: Braintree
description: Take invoice payments by card, PayPal and Google Pay through Braintree.
---

# Braintree

The Braintree plugin takes invoice payments through Braintree's Drop-in UI. The card fields are served by Braintree
inside the checkout page, so card data never reaches the panel.

> **Test status:** this plugin has **not yet been tested against the Braintree sandbox**. Its unit tests run against a
> fake HTTP handler with answers shaped after the Braintree GraphQL and webhook documentation. Run a sandbox payment,
> a refund and a webhook before you switch to live.

## How a payment works

1. The client chooses Braintree for an invoice. The plugin keeps the payment (amount, currency, return address) and
   sends the payer to its checkout page at `https://<your panel>/api/plugins/braintree/callback/checkout`.
2. The page shows Drop-in with a client token made for that visit. When the payer submits, Braintree gives the page a
   single use nonce and the payer is sent back to the panel with it.
3. The plugin charges the kept amount with the nonce, once. The amount never comes from the browser. The Braintree
   order id is the invoice number followed by a random suffix, and the charge is made under a claim on it, so a payer
   who comes back twice is charged once.
4. The invoice is marked paid only when Braintree reports the transaction as captured
   (`SUBMITTED_FOR_SETTLEMENT` or later) with the order id, the amount and the currency the plugin kept. When Braintree
   cannot be reached or its answer does not check out, the payment stays pending and is never marked paid.

## Before you start

- A Braintree account. The sandbox and the live account are separate, with separate keys.
- An API key pair from **Settings > API** in the Braintree Control Panel.
- Optionally, the ID of the merchant account that should receive the payments. Its currency must be the currency you
  select in the plugin.

## Settings

| Setting | What to enter |
|---|---|
| Mode | `Sandbox` or `Live`. |
| Currency | The currency of the merchant account. Only invoices in this currency are offered Braintree. |
| Public key | The public key of the API key pair. |
| Private key | The private key. It is stored encrypted and never shown again or written to a log. |
| Merchant account ID | Optional. Empty uses the default merchant account. |
| 3-D Secure, PayPal, Google Pay | Turn on only what is enabled in the Braintree Control Panel. |
| Google Pay merchant ID | Optional; Google asks for it in the live environment. |
| Collect device data | Sends device data to the Braintree fraud tools. |
| Statement descriptor | Optional, up to 22 characters, for example `COMPANY*HOSTING`. |

Use **Test Connection** on the Integrations page: it pings Braintree with the saved keys.

## Webhooks

Webhooks are optional; without them the panel reads pending payments on its own schedule. For faster updates, add a
webhook in the Control Panel (**Settings > Webhooks**) with the address

```text
https://<your panel>/api/plugins/braintree/callback/webhook
```

and select the transaction notifications, such as *Transaction Settled* and *Transaction Settlement Declined*. Every
notification is verified with its `bt_signature` against your keys before it is read, and one with a wrong signature is
refused with `403`. A verified notification only asks the panel to read the payment again from Braintree; it never
marks an invoice paid by itself.

## Refunds and cancelling

- Full and partial refunds carry the panel's refund id as the Braintree order id of the refund, so a retried refund is
  never sent twice.
- Braintree refunds only settled transactions. A full refund before settlement voids the transaction instead; a partial
  refund before settlement is refused, so try again once the payment has settled.
- Cancelling an invoice before the payer has paid takes the payment off the checkout page. A charged payment cannot be
  cancelled; refund it instead.

## Limits

- A payment waits on the checkout page for one day.
- Saved payment methods (vaulting) are not supported.
