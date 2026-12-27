namespace Api.Integrations.Sibs
{
    public sealed record CheckoutRequest(CheckoutMerchant Merchant, CheckoutTransaction Transaction);

    public sealed record CheckoutMerchant(string TerminalId, string Channel, string MerchantTransactionId);

    public sealed record CheckoutTransaction(
        string TransactionTimestamp, string Description, bool Moto, string PaymentType,
        SibsAmount Amount, string[] PaymentMethod);

    /// <summary>
    /// SIBS returns the value sometimes as a number, other times as text. Both are accepted.
    /// </summary>
    public sealed record SibsAmount(decimal Value, string? Currency);

    public sealed record ReturnStatus(string? StatusCode, string? StatusMsg, string? StatusDescription);

    public sealed record CheckoutResponse(string? TransactionId, string? TransactionSignature, ReturnStatus? ReturnStatus);

    public sealed record MbWayPurchaseRequest(string CustomerPhone);

    /// <summary>
    /// Fields common to the purchase, status inquiry, and webhook.
    /// </summary>
    public sealed record TransactionResult(
        string? TransactionId, string? PaymentStatus, SibsAmount? Amount, ReturnStatus? ReturnStatus,
        string? NotificationId);

}
