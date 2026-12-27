# Introduction

This project shows how to accept MB WAY payments from a .NET 9 API through the SIBS Payment Gateway v2, using server-to-server calls.

## Endpoints

| Method | Route | Description |
| --- | --- | --- |
| `POST` | `/payments` | Sends a payment request to the customer |
| `GET` | `/payments/{transactionId}` | Returns the current payment status |
| `POST` | `/webhooks/sibs` | Receives SIBS notifications |

## Structure

| Type | Responsibility |
| --- | --- |
| <xref:Api.Controllers.PaymentController> | Validates requests, creates payments and looks up their status |
| <xref:Api.Controllers.PaymentWebhookController> | Receives and acknowledges SIBS notifications |
| <xref:Api.Integrations.Sibs.SibsClient> | Calls the SIBS checkout, purchase and status endpoints |
| <xref:Api.Integrations.Sibs.WebhookDecryptor> | Decrypts and authenticates webhook payloads |
| <xref:Api.Payments.PaymentStore> | Keeps payments in memory and prevents duplicate charges |

## Limits of the sample

Before using this code in production, address at least the following:

- **Storage:** payments are lost when the application restarts, and are not shared between instances.
- **Authentication:** anyone who can reach the API can create and read payments.
- **Pending payments:** no background job checks them. They change only through a webhook or a call to `GET /payments/{transactionId}`.

## Next step

Follow [Getting Started](getting-started.md) to run the API against the SIBS sandbox.
