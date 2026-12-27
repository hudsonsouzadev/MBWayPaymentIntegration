using System.ComponentModel.DataAnnotations;

namespace Api.Integrations.Sibs
{
    public sealed class SibsOptions
    {
        public const string Section = "Sibs";

        /// <summary>
        /// SIBS ROOT_URL. Defaults to the sandbox.
        /// </summary>
        [Required, Url]
        public string BaseUrl { get; set; } = "https://spg.qly.site1.sibs.pt/api/v2";

        /// <summary>
        /// Sent in the X-IBM-Client-Id header.
        /// </summary>
        [Required]
        public string ClientId { get; set; } = "";

        /// <summary>
        /// Bearer token, created in the SIBS Backoffice.
        /// </summary>
        [Required]
        public string AuthToken { get; set; } = "";

        [Required]
        public string TerminalId { get; set; } = "";

        /// <summary>
        /// Webhook key, in Base64. Without it, the webhook returns a 503 response, 
        /// leaving status polling as the only option.
        /// </summary>
        public string? WebhookSecret { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public bool Enabled { get; set; }

        public bool HasValidWebhookSecret() =>
            string.IsNullOrEmpty(WebhookSecret) ||
            (Convert.TryFromBase64String(WebhookSecret, new byte[WebhookSecret.Length], out var length) && length == 32);
    }
}
