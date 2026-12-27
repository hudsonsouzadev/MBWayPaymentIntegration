# MB WAY Payment Integration

<p>
  <img src="https://skillicons.dev/icons?i=dotnet" alt=".NET" width="50" height="50" />
  <img src="https://skillicons.dev/icons?i=cs" alt="C#" width="50" height="50" />
  <img src=".github/assets/mbway.svg" alt="MB WAY" width="50" height="50" />
  <img src=".github/assets/sibs.svg" alt="SIBS" width="50" height="50" />
  <img src=".github/assets/swagger.svg" alt="Swagger" width="50" height="50" />
  <img src=".github/assets/openapi.svg" alt="OpenAPI" width="50" height="50" />
  <img src=".github/assets/https.svg" alt="HTTPS" width="50" height="50" />
</p>

A .NET 9 API that charges customers through MB WAY, using the SIBS Payment Gateway v2.

You send an order, an amount and a phone number. The customer approves the payment in the MB WAY app, and the API tracks the result through SIBS webhooks or a status lookup.

This is a sample project: payments are kept in memory and the endpoints have no authentication.

## Running

You need the .NET 9 SDK and SIBS sandbox credentials. In PowerShell:

```powershell
$env:Sibs__ClientId = "<client id>"
$env:Sibs__AuthToken = "<bearer token>"
$env:Sibs__TerminalId = "<terminal id>"
$env:Sibs__WebhookSecret = "<webhook key>" # optional, enables the webhook

cd WebMinimalApi
dotnet run --project src/Api
```

Swagger is available at http://localhost:5008/swagger. Requests go to the SIBS sandbox unless you change `Sibs__BaseUrl`.

To serve the API over HTTPS, add `--launch-profile https` and use https://localhost:7090/swagger.

## Endpoints

| Method | Route | Description |
| --- | --- | --- |
| `POST` | `/payments` | Sends a payment request to the customer |
| `GET` | `/payments/{transactionId}` | Returns the current payment status |
| `POST` | `/webhooks/sibs` | Receives SIBS notifications |

Example body for `POST /payments`:

```json
{
  "orderId": "ORDER-1001",
  "amount": 12.50,
  "mobileNumber": "351#912345678",
  "description": "Order 1001"
}
```

A payment starts as `Pending` and ends as `Paid`, `Declined`, `Expired` or `Failed`.

## License

[MIT](LICENSE). Logos belong to their respective owners.
