namespace Api.Payments
{
    /// <summary>Request data required to create a payment.</summary>
    public sealed record CreatePaymentRequest(
        string? OrderId,
        decimal Amount,
        string? MobileNumber,
        string? Description);
}
