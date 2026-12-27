using Api.Integrations.Sibs;
using Api.Payments;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace Api.Controllers
{
    [ApiController]
    [Route("payments")]
    public sealed partial class PaymentController(
        SibsClient sibs,
        PaymentStore store,
        ILogger<PaymentController> logger) : ControllerBase
    {
        private const int MaximumOrderIdLength = 26;
        private const int MaximumAmountDecimalPlaces = 2;
        private const int MaximumDescriptionLength = 100;
        private const int TransactionIdSuffixLength = 8;
        public const string CreatePaymentPolicy = "create-payment";

        [HttpPost]
        [EnableRateLimiting(CreatePaymentPolicy)]
        public async Task<IActionResult> CreateAsync([FromBody] CreatePaymentRequest request)
        {
            var errors = Validate(request);
            if (errors.Count > 0)
            {
                return ValidationProblem(new ValidationProblemDetails(errors));
            }

            var orderId = request.OrderId!;
            if (!store.TryReserve(orderId))
            {
                return Problem(
                    "This order is already paid or has a payment in progress.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            // SIBS requires a unique transaction ID of at most 35 characters.
            var merchantTransactionId = $"{orderId}-{Guid.NewGuid().ToString("N")[..TransactionIdSuffixLength]}";

            // Do not use the HTTP request token: the flow must finish if the browser closes the connection.
            CheckoutResponse checkout;
            try
            {
                checkout = await sibs.CreateCheckoutAsync(
                    merchantTransactionId,
                    request.Amount,
                    request.Description ?? $"Order {orderId}",
                    CancellationToken.None);
            }
            catch (Exception ex) when (IsGatewayFailure(ex))
            {
                // The customer has not been contacted, so retrying is safe.
                logger.LogError(ex, "Checkout failed for {OrderId}", orderId);
                store.Release(orderId);
                return GatewayProblem("Unable to create the checkout. You can try again.");
            }

            if (checkout is not
                {
                    ReturnStatus.StatusCode: "000",
                    TransactionId.Length: > 0,
                    TransactionSignature.Length: > 0
                })
            {
                logger.LogError(
                    "Checkout rejected for {OrderId}: {Code} {Message}",
                    orderId,
                    checkout.ReturnStatus?.StatusCode,
                    checkout.ReturnStatus?.StatusMsg);
                store.Release(orderId);
                return GatewayProblem("SIBS rejected the checkout. You can try again.");
            }

            // Store the payment before purchase so the webhook can always find the transaction.
            var payment = new Payment(
                checkout.TransactionId,
                orderId,
                merchantTransactionId,
                request.Amount,
                PaymentStatus.Pending);
            store.Add(payment);

            try
            {
                var purchase = await sibs.PurchaseAsync(
                    payment.TransactionId,
                    checkout.TransactionSignature,
                    request.MobileNumber!,
                    CancellationToken.None);

                // This response does not confirm payment. Only an immediate rejection is conclusive;
                // otherwise, keep the payment pending until a webhook or status lookup arrives.
                var purchaseStatus = Payment.FromSibs(purchase.PaymentStatus);
                if (purchaseStatus is PaymentStatus.Declined or PaymentStatus.Failed)
                {
                    logger.LogWarning(
                        "Purchase {TransactionId} rejected: {Code} {Message}",
                        payment.TransactionId,
                        purchase.ReturnStatus?.StatusCode,
                        purchase.ReturnStatus?.StatusMsg);
                    payment = store.Complete(payment.TransactionId, purchaseStatus.Value)!;
                }
            }
            catch (HttpRequestException ex) when (ex.StatusCode is
                HttpStatusCode.BadRequest or
                HttpStatusCode.Unauthorized or
                HttpStatusCode.Forbidden or
                HttpStatusCode.NotFound or
                HttpStatusCode.UnprocessableEntity)
            {
                logger.LogError(ex, "SIBS rejected purchase {TransactionId}", payment.TransactionId);
                store.Complete(payment.TransactionId, PaymentStatus.Failed);
                return GatewayProblem("SIBS rejected the MB WAY payment request. You can try again.");
            }
            catch (Exception ex) when (IsGatewayFailure(ex))
            {
                // The request may have reached the customer; keep it pending until a status lookup clarifies it.
                logger.LogError(ex, "Purchase {TransactionId} returned no conclusive response", payment.TransactionId);
            }

            return Accepted($"/payments/{payment.TransactionId}", payment);
        }

        [HttpGet("{transactionId}")]
        public async Task<IActionResult> GetAsync(string transactionId, CancellationToken ct)
        {
            var payment = store.Find(transactionId);
            if (payment is null)
            {
                return NotFound();
            }

            if (payment.IsOpen)
            {
                try
                {
                    payment = Apply(payment, await sibs.GetStatusAsync(transactionId, ct), store, logger);
                }
                catch (Exception ex) when (IsGatewayFailure(ex) && !ct.IsCancellationRequested)
                {
                    logger.LogWarning(ex, "Status lookup failed for {TransactionId}", transactionId);
                }
            }

            return Ok(payment);
        }

        /// <summary>Applies the result of a status lookup or webhook.</summary>
        internal static Payment Apply(
            Payment payment,
            TransactionResult result,
            PaymentStore store,
            ILogger logger)
        {
            if (Payment.FromSibs(result.PaymentStatus) is not { } status)
            {
                return payment;
            }

            if (status is PaymentStatus.Paid &&
                result.Amount is { } amount &&
                (amount.Value != payment.Amount || amount.Currency is not (null or "EUR")))
            {
                logger.LogError(
                    "Paid amount mismatch for {TransactionId}: expected {Expected} EUR, received {Value} {Currency}",
                    payment.TransactionId,
                    payment.Amount,
                    amount.Value,
                    amount.Currency);
                return payment;
            }

            return store.Complete(payment.TransactionId, status) ?? payment;
        }

        private static bool IsGatewayFailure(Exception ex) =>
            ex is HttpRequestException or OperationCanceledException or JsonException;

        private ObjectResult GatewayProblem(string detail) =>
            Problem(detail, statusCode: StatusCodes.Status502BadGateway);

        private static Dictionary<string, string[]> Validate(CreatePaymentRequest request)
        {
            var errors = new Dictionary<string, string[]>();

            if (request.OrderId is null || !OrderIdFormat().IsMatch(request.OrderId))
            {
                errors["orderId"] =
                [
                    $"Required; 1 to {MaximumOrderIdLength} characters: letters, digits, '-' or '_'."
                ];
            }

            if (request.Amount <= 0 ||
                decimal.Round(request.Amount, MaximumAmountDecimalPlaces) != request.Amount)
            {
                errors["amount"] =
                [
                    $"Must be positive and have at most {MaximumAmountDecimalPlaces} decimal places."
                ];
            }

            if (request.MobileNumber is null || !MobileFormat().IsMatch(request.MobileNumber))
            {
                errors["mobileNumber"] =
                [
                    "Format: country code#number, for example 351#912345678."
                ];
            }

            if (request.Description?.Length > MaximumDescriptionLength)
            {
                errors["description"] =
                [
                    $"Must not exceed {MaximumDescriptionLength} characters."
                ];
            }

            return errors;
        }

        private static Regex OrderIdFormat() => new(@"\A[A-Za-z0-9_-]{1,26}\z");

        [GeneratedRegex(
            @"\A[0-9]{1,3}#[0-9]{4,14}\z")]
        private static partial Regex MobileFormat();
    }
}
