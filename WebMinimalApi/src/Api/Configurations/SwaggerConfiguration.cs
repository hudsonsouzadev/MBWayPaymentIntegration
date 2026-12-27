using Microsoft.OpenApi.Models;

namespace Api.Configurations
{
    public static class SwaggerConfiguration
    {
        public static IServiceCollection AddSwaggerConfiguration(this IServiceCollection services)
        {
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "SIBS MB WAY Payments API",
                    Version = "v1",
                    Description = "API for creating and tracking MB WAY payments."
                });
            });

            return services;
        }

        public static WebApplication UseSwaggerApi(this WebApplication app)
        {
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("v1/swagger.json", "SIBS MB WAY Payments API v1");
                options.RoutePrefix = "swagger";
            });

            return app;
        }
    }
}

