# Webhooks

SIBS sends payment results to `POST /webhooks/sibs`. Webhooks are optional: without them, call `GET /payments/{transactionId}` to update a pending payment.

## Setup

1. Set `Sibs__WebhookSecret` to the webhook key. It must be a Base64 value that decodes to 32 bytes.
2. Expose the API at a public HTTPS address.
3. Register `https://<your-host>/webhooks/sibs` as the notification URL in SIBS.

## Decryption

The payload is encrypted with AES-256-GCM. All parts are encoded in Base64:

| Part | Source |
| --- | --- |
| Key | `Sibs__WebhookSecret` |
| Initialization vector | `X-Initialization-Vector` header |
| Authentication tag | `X-Authentication-Tag` header |
| Encrypted content | Request body, up to 64 KB |

The authentication tag proves that the sender has the key and that the content was not changed. See <xref:Api.Integrations.Sibs.WebhookDecryptor>.

## Responses

| Code | Reason |
| --- | --- |
| `200` | The notification was accepted |
| `400` | The payload could not be decrypted, or has no notification ID |
| `503` | `WebhookSecret` is not configured |

An accepted notification is acknowledged with its own ID. SIBS sends the notification again if the acknowledgment is missing or has a different ID:

```json
{
  "statusCode": "000",
  "statusMsg": "Success",
  "notificationID": "<notification id>"
}
```

Notifications for unknown transactions, such as Backoffice tests, are also acknowledged and logged as warnings.

## Repeated and late notifications

Once a payment has a final status, later notifications do not change it, with one exception: a late `Success` always sets the payment to `Paid`, because the customer was charged.

## Troubleshooting

- **Every notification returns `400`:** check that the key is correct and decodes to 32 bytes. The key is not validated at startup.
- **Accepted, but the payment does not change:** check the logs for an unknown transaction or an amount mismatch. Payments are lost when the application restarts.
