using System.Text.Json.Serialization;

namespace Api.Payments
{
    /// <summary>
    /// Acknowledgment expected by SIBS. A missing acknowledgment or a different notification ID
    /// causes the notification to be retried.
    /// </summary>
    public sealed record WebhookAck(
        string StatusCode,
        string StatusMsg,
        [property: JsonPropertyName("notificationID")] string NotificationId)
    {
        // Version 2 documentation (E.1.3) specifies "000"; older pages specify "200".
        public static WebhookAck For(string notificationId) => new("000", "Success", notificationId);
    }
}