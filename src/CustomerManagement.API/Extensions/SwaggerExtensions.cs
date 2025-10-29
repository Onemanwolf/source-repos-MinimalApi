namespace CustomerManagement.API.Extensions;

public static class SwaggerExtensions
{
    public static IServiceCollection AddSwaggerDocumentation(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
            {
                Title = "Customer Management API",
                Version = "v1",
                Description = "A Clean Architecture API for managing customers with MongoDB and Kafka integration",
                Contact = new Microsoft.OpenApi.Models.OpenApiContact
                {
                    Name = "Customer Management Team"
                }
            });
        });

        return services;
    }

    public static IApplicationBuilder UseSwaggerDocumentation(this IApplicationBuilder app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "Customer Management API v1");
            options.RoutePrefix = "swagger";
        });

        return app;
    }
}
