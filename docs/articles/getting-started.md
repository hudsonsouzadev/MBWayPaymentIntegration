# Getting Started

## Prerequisites

- .NET 9 SDK
- SIBS sandbox credentials: client ID, Bearer token and terminal ID

## Configure the credentials

Settings are read from the `Sibs` section. Use environment variables so that credentials stay out of source control:

```powershell
$env:Sibs__ClientId = "<client id>"
$env:Sibs__AuthToken = "<bearer token>"
$env:Sibs__TerminalId = "<terminal id>"
$env:Sibs__WebhookSecret = "<webhook key>" # optional, enables the webhook
```

| Setting | Required | Description |
| --- | --- | --- |
| `ClientId` | Yes | Sent in the `X-IBM-Client-Id` header |
| `AuthToken` | Yes | Bearer token created in the SIBS Backoffice |
| `TerminalId` | Yes | Terminal that receives the payments |
| `BaseUrl` | No | Defaults to the sandbox, `https://spg.qly.site1.sibs.pt/api/v2` |
| `WebhookSecret` | No | Base64 key used to decrypt [webhooks](webhooks.md) |

> [!NOTE]
> Settings are not validated at startup. If a required value is missing, the application starts, but calls to the payment endpoints fail.

## Run the API

```powershell
cd WebMinimalApi
dotnet run --project src/Api
```

Swagger is available at `http://localhost:5008/swagger`. For HTTPS, add `--launch-profile https` and use `https://localhost:7090/swagger`.

## Create a payment

```powershell
$body = @{
    orderId      = "ORDER-1001"
    amount       = 12.50
    mobileNumber = "351#912345678"
    description  = "Order 1001"
} | ConvertTo-Json

$payment = Invoke-RestMethod http://localhost:5008/payments -Method Post -ContentType "application/json" -Body $body
$payment
```

| Field | Rules |
| --- | --- |
| `orderId` | Required. 1 to 26 letters, digits, `-` or `_` |
| `amount` | Positive, in euros, with at most 2 decimal places |
| `mobileNumber` | Required. Country code, `#` and number |
| `description` | Optional. Up to 100 characters |

The API answers `202 Accepted` with the payment, normally in the `Pending` status.

## Check the status

```powershell
Invoke-RestMethod "http://localhost:5008/payments/$($payment.transactionId)"
```

While the payment is pending, this call also asks SIBS for the latest status. See [Payment Flow](payment-flow.md) for what each status means.
