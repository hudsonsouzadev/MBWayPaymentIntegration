# Payment Flow

Creating a payment takes two calls to SIBS. The customer is contacted only by the second one.

```mermaid
sequenceDiagram
    participant Client
    participant API
    participant SIBS
    participant Customer
    Client->>API: POST /payments
    API->>SIBS: Create checkout (Bearer token)
    SIBS-->>API: Transaction ID and signature
    API->>SIBS: MB WAY purchase (Digest signature)
    SIBS->>Customer: Approval request in the app
    API-->>Client: 202 Accepted
    Customer->>SIBS: Approves or declines
    SIBS->>API: Webhook with the result
    API-->>SIBS: Acknowledgment
```

A `202 Accepted` response does not mean that the customer has paid. Deliver the order only when the status is `Paid`.

## Statuses

| SIBS status | API status | Meaning |
| --- | --- | --- |
| `Success` | `Paid` | The customer was charged |
| `Declined` | `Declined` | The payment was declined |
| `Timeout` | `Expired` | The payment was not approved in time |
| `Error` | `Failed` | The payment failed |
| Any other value | Unchanged | A new payment stays `Pending` |

If SIBS reports a paid amount or currency that differs from the original payment, the API logs an error and leaves the status unchanged.

## Duplicate charges

- An order that is `Paid`, `Pending` or being created is refused with `409 Conflict`. After `Declined`, `Expired` or `Failed`, the same order can be tried again.
- Calls to SIBS are not retried automatically, because a retry could send the customer a second request.
- If the purchase call ends without a conclusive answer, such as a timeout, the payment stays `Pending`. The customer may already have received the request.

## Error responses

| Code | Endpoint | Reason |
| --- | --- | --- |
| `400` | `POST /payments` | A field is invalid |
| `404` | `GET /payments/{transactionId}` | The transaction is unknown |
| `409` | `POST /payments` | The order is paid or has a payment in progress |
| `429` | `POST /payments` | More than 10 requests in a minute from the same IP address |
| `502` | `POST /payments` | SIBS was unavailable during checkout, or rejected the checkout or purchase |

If a status lookup fails, `GET /payments/{transactionId}` still returns `200` with the last known status.
