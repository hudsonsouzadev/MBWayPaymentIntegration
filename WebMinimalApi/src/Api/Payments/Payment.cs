using System.Text.Json.Serialization;

namespace Api.Payments
{
    public sealed record Payment(
        string TransactionId,
        string OrderId,
        string MerchantTransactionId,
        decimal Amount,
        PaymentStatus Status)
    {
        [JsonIgnore]
        public bool IsOpen => Status is PaymentStatus.Pending;

        /// <summary>
        /// Maps the SIBS payment status. "Pending" and unknown values return null,
        /// leaving the payment's current status unchanged.
        /// </summary>
        public static PaymentStatus? FromSibs(string? paymentStatus) => paymentStatus switch
        {
            "Success" => PaymentStatus.Paid,
            "Declined" => PaymentStatus.Declined,
            "Timeout" => PaymentStatus.Expired,
            "Error" => PaymentStatus.Failed,
            _ => null
        };
    }
}
