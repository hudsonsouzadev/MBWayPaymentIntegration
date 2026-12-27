using Api.Integrations.Sibs;
using Api.Payments;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace Api.Controllers
{
    [ApiController]
    [Route("webhooks/sibs")]
    public sealed class PaymentWebhookController(
        IOptions<SibsOptions> options,
        PaymentStore store,
        ILogger<PaymentWebhookController> logger) : ControllerBase
    {
        private const int MaximumRequestBodySizeBytes = 64 * 1024;

        [HttpPost]
        [RequestSizeLimit(MaximumRequestBodySizeBytes)]
        public async Task<IActionResult> ReceiveAsync(CancellationToken ct)
        {
            if (string.IsNullOrEmpty(options.Value.WebhookSecret))
            {
                return Problem(
                    "Sibs:WebhookSecret is not configured.",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            using var reader = new StreamReader(Request.Body);
            var notification = WebhookDecryptor.TryDecrypt(
                options.Value.WebhookSecret,
                Request.Headers["X-Initialization-Vector"],
                Request.Headers["X-Authentication-Tag"],
                await reader.ReadToEndAsync(ct));

            if (notification is not { NotificationId.Length: > 0 })
            {
                logger.LogWarning("Webhook rejected: unable to decrypt or validate the payload");
                return BadRequest();
            }

            // Unknown transactions, such as Backoffice test notifications, are still acknowledged.
            if (notification.TransactionId is { } id && store.Find(id) is { } payment)
            {
                PaymentController.Apply(payment, notification, store, logger);
            }
            else
            {
                logger.LogWarning(
                    "Webhook received for unknown transaction: {TransactionId}",
                    notification.TransactionId);
            }

            return Ok(WebhookAck.For(notification.NotificationId));
        }
    }
}