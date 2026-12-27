using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Api.Integrations.Sibs
{
    /// <summary> 
    /// SIBS Payment Gateway v2 Server-to-Server client, exclusive to MB WAY.
    /// </summary>
    public sealed class SibsClient(HttpClient http, IOptions<SibsOptions> options)
    {
        private readonly SibsOptions _options = options.Value;

        /// <summary>
        /// Step 1: Create the checkout. The customer is not contacted.
        /// </summary>
        public Task<CheckoutResponse> CreateCheckoutAsync(
            string merchantTransactionId, decimal amount, string description, CancellationToken ct)
        {
            var body = new CheckoutRequest(
                new CheckoutMerchant(_options.TerminalId, "web", merchantTransactionId),
                new CheckoutTransaction(
                    DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
                    description, Moto: false, PaymentType: "PURS",
                    new SibsAmount(amount, "EUR"), PaymentMethod: ["MBWAY"]));

            return SendAsync<CheckoutResponse>(HttpMethod.Post, "payments", Bearer, body, ct);
        }

        /// <summary>
        /// Step 2: Send the request to the customer's MB WAY app.
        /// </summary>
        public Task<TransactionResult> PurchaseAsync(
            string transactionId, string transactionSignature, string customerPhone, CancellationToken ct) =>
            SendAsync<TransactionResult>(
                HttpMethod.Post, $"payments/{Uri.EscapeDataString(transactionId)}/mbway-id/purchase",
                new AuthenticationHeaderValue("Digest", transactionSignature),
                new MbWayPurchaseRequest(customerPhone), ct);

        public Task<TransactionResult> GetStatusAsync(string transactionId, CancellationToken ct) =>
            SendAsync<TransactionResult>(
                HttpMethod.Get, $"payments/{Uri.EscapeDataString(transactionId)}/status", Bearer, body: null, ct);

        private AuthenticationHeaderValue Bearer => new("Bearer", _options.AuthToken);

        private async Task<T> SendAsync<T>(
            HttpMethod method, string path, AuthenticationHeaderValue authorization, object? body, CancellationToken ct)
        {
            using var request = new HttpRequestMessage(method, $"{_options.BaseUrl.TrimEnd('/')}/{path}");
            request.Headers.Authorization = authorization;
            request.Headers.Add("X-IBM-Client-Id", _options.ClientId);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            if (body is not null)
            {
                request.Content = JsonContent.Create(body, body.GetType());
                await request.Content.LoadIntoBufferAsync(ct); // send Content-Length instead of chunked
            }

            using var response = await http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<T>(ct)
                   ?? throw new JsonException("Resposta vazia da SIBS.");
        }
    }
}
