using CustomerManagement.Application.Interfaces;
using CustomerManagement.Domain.Repositories;
using CustomerManagement.Infrastructure.Kafka.Configuration;
using CustomerManagement.Infrastructure.Kafka.HealthChecks;
using CustomerManagement.Infrastructure.Kafka.Producers;
using CustomerManagement.Infrastructure.MongoDB.Configuration;
using CustomerManagement.Infrastructure.MongoDB.Context;
using CustomerManagement.Infrastructure.MongoDB.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerManagement.Infrastructure.Extensions;

public static class InfrastructureExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // MongoDB
        services.Configure<MongoDbSettings>(configuration.GetSection("MongoDbSettings"));
        services.AddSingleton<MongoDbContext>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();

        // Kafka
        services.Configure<KafkaSettings>(configuration.GetSection("KafkaSettings"));
        services.AddSingleton<IMessagePublisher, KafkaProducer>();

        // Health Checks
        services.AddHealthChecks()
            .AddCheck<KafkaHealthCheck>("kafka");

        return services;
    }
}
