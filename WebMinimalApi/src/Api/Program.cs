using Api.Configurations;
using Api.Controllers;
using Api.Integrations.Sibs;
using Api.Payments;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

internal static class Program
{
    private const int HttpClientTimeoutSeconds = 30;
    private const int CreatePaymentPermitLimit = 10;
    private static readonly TimeSpan CreatePaymentWindow = TimeSpan.FromMinutes(1);

    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddOptions<SibsOptions>()
            .BindConfiguration(SibsOptions.Section)
            .ValidateDataAnnotations();
            //.Validate(
            //    options => options.HasValidWebhookSecret(),
            //    "Sibs:WebhookSecret must be a Base64-encoded 32-byte value (AES-256).")
            //.ValidateOnStart();

        // Automatic retries could send a duplicate payment request to the customer.
        builder.Services.AddHttpClient<SibsClient>(
            http => http.Timeout = TimeSpan.FromSeconds(HttpClientTimeoutSeconds));

        builder.Services.AddSingleton<PaymentStore>();
        builder.Services.AddProblemDetails();
        builder.Services.AddControllers()
            .AddJsonOptions(options =>
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        builder.Services.AddSwaggerConfiguration();

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(
                PaymentController.CreatePaymentPolicy,
                context => RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = CreatePaymentPermitLimit,
                        Window = CreatePaymentWindow
                    }));
        });

        var app = builder.Build();

        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            StatusCodeSelector = exception =>
                exception is BadHttpRequestException badRequest
                    ? badRequest.StatusCode
                    : StatusCodes.Status500InternalServerError
        });
        app.UseStatusCodePages();
        app.UseRateLimiter();
        app.UseSwaggerApi();

        app.MapControllers();
        app.Run();
    }
}