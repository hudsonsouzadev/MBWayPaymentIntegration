using System.Security.Cryptography;
using System.Text.Json;

namespace Api.Integrations.Sibs
{
    /// <summary>
    /// Decrypt the webhook: AES-256-GCM, with the key, body, IV, and tag provided in Base64.
    /// The GCM tag ensures that the content originated from someone who possesses the key and has not been altered.
    /// </summary>
    public static class WebhookDecryptor
    {
        public static TransactionResult? TryDecrypt(string secret, string? iv, string? tag, string body)
        {
            if (string.IsNullOrEmpty(iv) || string.IsNullOrEmpty(tag)) return null;

            try
            {
                var cipher = Convert.FromBase64String(body);
                var plain = new byte[cipher.Length];

                using var aes = new AesGcm(Convert.FromBase64String(secret), tagSizeInBytes: 16);
                aes.Decrypt(Convert.FromBase64String(iv), cipher, Convert.FromBase64String(tag), plain);

                return JsonSerializer.Deserialize<TransactionResult>(plain, JsonSerializerOptions.Web);
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException or CryptographicException or JsonException)
            {
                return null;
            }
        }
    }
}
