# Agent 4: Infrastructure Layer - Kafka Message Producer

## ⚠️ MANDATORY: Read Standards First

**Before starting this agent, you MUST read and understand:**
📋 **[MASTER-STANDARDS.md](./MASTER-STANDARDS.md)** - Clean Architecture, DDD, and .NET coding standards

This document defines the mandatory standards for:
- Clean Architecture principles and dependency rules
- Infrastructure Layer requirements (Interface implementation, Error handling)
- .NET coding standards and async/await patterns
- Dependency Injection patterns
- Security standards (configuration management)

**All code must comply with these standards.** Violations will be caught in Agent 7 (Quality Control).

---

## Objective
Implement Kafka messaging infrastructure to publish domain events. This provides the concrete implementation of the IMessagePublisher interface for publishing CustomerCreatedEvent to Kafka topics.

## Context
The Infrastructure layer implements the messaging abstraction defined in the Application layer:
- **Message Publishing**: Send domain events to Kafka topics
- **Serialization**: Convert domain events to JSON for Kafka
- **Configuration**: Kafka producer settings and connection
- **Error Handling**: Graceful handling of messaging failures

## Dependencies
**Requires Agent 1 Complete**: Needs domain events (CustomerCreatedEvent).
**Requires Agent 2 Complete**: Needs IMessagePublisher interface from Application layer.

## Detailed Tasks

### Step 1: Add Application Project Reference
```bash
# Add reference to Application project (if not already added)
dotnet add src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj reference src/CustomerManagement.Application/CustomerManagement.Application.csproj
```

### Step 2: Add Kafka NuGet Package
```bash
# Add Confluent.Kafka package
dotnet add src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj package Confluent.Kafka
```

### Step 3: Implement Kafka Configuration

**File**: `src/CustomerManagement.Infrastructure/Messaging/Kafka/KafkaSettings.cs`
```csharp
namespace CustomerManagement.Infrastructure.Messaging.Kafka;

public class KafkaSettings
{
    public string BootstrapServers { get; set; } = "localhost:9092";
    public string ClientId { get; set; } = "customer-management-api";
    public int MessageTimeoutMs { get; set; } = 10000;
    public bool EnableIdempotence { get; set; } = true;
}
```

### Step 4: Implement Kafka Producer

**File**: `src/CustomerManagement.Infrastructure/Messaging/Kafka/KafkaProducer.cs`
```csharp
using Confluent.Kafka;
using CustomerManagement.Application.Interfaces;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CustomerManagement.Infrastructure.Messaging.Kafka;

public class KafkaProducer : IMessagePublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaProducer> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public KafkaProducer(KafkaSettings settings, ILogger<KafkaProducer> logger)
    {
        _logger = logger;

        var config = new ProducerConfig
        {
            BootstrapServers = settings.BootstrapServers,
            ClientId = settings.ClientId,
            EnableIdempotence = settings.EnableIdempotence,
            MessageTimeoutMs = settings.MessageTimeoutMs,
            Acks = Acks.All,
            // Retry settings
            MessageSendMaxRetries = 3,
            RetryBackoffMs = 100
        };

        _producer = new ProducerBuilder<string, string>(config)
            .SetErrorHandler(OnError)
            .SetLogHandler(OnLog)
            .Build();

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        _logger.LogInformation("Kafka producer initialized with bootstrap servers: {BootstrapServers}",
            settings.BootstrapServers);
    }

    public async Task PublishAsync<T>(string topic, T message, CancellationToken cancellationToken = default)
        where T : class
    {
        try
        {
            var messageJson = JsonSerializer.Serialize(message, _jsonOptions);
            var key = GenerateMessageKey(message);

            var kafkaMessage = new Message<string, string>
            {
                Key = key,
                Value = messageJson,
                Timestamp = new Timestamp(DateTime.UtcNow)
            };

            _logger.LogInformation("Publishing message to topic '{Topic}' with key '{Key}'", topic, key);

            var deliveryResult = await _producer.ProduceAsync(topic, kafkaMessage, cancellationToken);

            _logger.LogInformation(
                "Message delivered to topic '{Topic}', partition {Partition}, offset {Offset}",
                deliveryResult.Topic,
                deliveryResult.Partition.Value,
                deliveryResult.Offset.Value);
        }
        catch (ProduceException<string, string> ex)
        {
            _logger.LogError(ex,
                "Failed to deliver message to topic '{Topic}'. Error: {ErrorReason}",
                topic,
                ex.Error.Reason);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while publishing message to topic '{Topic}'", topic);
            throw;
        }
    }

    private string GenerateMessageKey<T>(T message) where T : class
    {
        // Try to extract an ID property for the key
        var idProperty = typeof(T).GetProperty("EventId")
            ?? typeof(T).GetProperty("Id")
            ?? typeof(T).GetProperty("CustomerId");

        if (idProperty != null)
        {
            var value = idProperty.GetValue(message);
            if (value != null)
            {
                return value.ToString() ?? Guid.NewGuid().ToString();
            }
        }

        return Guid.NewGuid().ToString();
    }

    private void OnError(IProducer<string, string> producer, Error error)
    {
        if (error.IsFatal)
        {
            _logger.LogCritical("Fatal Kafka error: {ErrorReason}", error.Reason);
        }
        else
        {
            _logger.LogError("Kafka error: {ErrorReason}", error.Reason);
        }
    }

    private void OnLog(IProducer<string, string> producer, LogMessage logMessage)
    {
        var logLevel = logMessage.Level switch
        {
            SyslogLevel.Emergency or SyslogLevel.Alert or SyslogLevel.Critical => LogLevel.Critical,
            SyslogLevel.Error => LogLevel.Error,
            SyslogLevel.Warning => LogLevel.Warning,
            SyslogLevel.Notice or SyslogLevel.Info => LogLevel.Information,
            SyslogLevel.Debug => LogLevel.Debug,
            _ => LogLevel.Information
        };

        _logger.Log(logLevel, "Kafka log: {Message}", logMessage.Message);
    }

    public void Dispose()
    {
        try
        {
            // Flush any pending messages
            _producer.Flush(TimeSpan.FromSeconds(10));
            _logger.LogInformation("Kafka producer flushed pending messages");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error flushing Kafka producer");
        }
        finally
        {
            _producer.Dispose();
            _logger.LogInformation("Kafka producer disposed");
        }
    }
}
```

### Step 5: Add Logging Package
```bash
# Add Microsoft.Extensions.Logging for ILogger support
dotnet add src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj package Microsoft.Extensions.Logging.Abstractions
```

### Step 6: Update Dependency Injection Extension

**File**: `src/CustomerManagement.Infrastructure/DependencyInjection.cs`

Update the existing file to include Kafka services:

```csharp
using CustomerManagement.Application.Interfaces;
using CustomerManagement.Domain.Repositories;
using CustomerManagement.Infrastructure.Messaging.Kafka;
using CustomerManagement.Infrastructure.Persistence.MongoDB;
using CustomerManagement.Infrastructure.Persistence.MongoDB.Context;
using CustomerManagement.Infrastructure.Persistence.MongoDB.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // MongoDB Configuration
        var mongoSettings = configuration.GetSection("MongoDbSettings").Get<MongoDbSettings>()
            ?? new MongoDbSettings();

        services.AddSingleton(mongoSettings);
        services.AddSingleton<MongoDbContext>();

        // Repositories
        services.AddScoped<ICustomerRepository, CustomerRepository>();

        // Kafka Configuration
        var kafkaSettings = configuration.GetSection("KafkaSettings").Get<KafkaSettings>()
            ?? new KafkaSettings();

        services.AddSingleton(kafkaSettings);
        services.AddSingleton<IMessagePublisher, KafkaProducer>();

        return services;
    }
}
```

### Step 7: Create Health Check for Kafka (Optional but Recommended)

**File**: `src/CustomerManagement.Infrastructure/Messaging/Kafka/KafkaHealthCheck.cs`
```csharp
using Confluent.Kafka;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CustomerManagement.Infrastructure.Messaging.Kafka;

public class KafkaHealthCheck : IHealthCheck
{
    private readonly KafkaSettings _settings;

    public KafkaHealthCheck(KafkaSettings settings)
    {
        _settings = settings;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var config = new AdminClientConfig
            {
                BootstrapServers = _settings.BootstrapServers,
                SocketTimeoutMs = 5000
            };

            using var adminClient = new AdminClientBuilder(config).Build();

            // Try to get metadata to verify connection
            var metadata = adminClient.GetMetadata(TimeSpan.FromSeconds(5));

            if (metadata.Brokers.Count > 0)
            {
                return HealthCheckResult.Healthy(
                    $"Kafka is healthy. Connected to {metadata.Brokers.Count} broker(s)");
            }

            return HealthCheckResult.Unhealthy("No Kafka brokers found");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "Kafka health check failed",
                ex);
        }
    }
}
```

### Step 8: Add Health Checks Package (if using health check)
```bash
# Add health checks package
dotnet add src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj package Microsoft.Extensions.Diagnostics.HealthChecks
```

## Technical Requirements

1. **Target Framework**: .NET 8.0
2. **Dependencies**:
   - Domain project (project reference)
   - Application project (project reference)
   - Confluent.Kafka (NuGet package)
   - Microsoft.Extensions.Logging.Abstractions
3. **Kafka Version**: Compatible with Kafka 2.x+
4. **Serialization**: Use System.Text.Json for message serialization
5. **Error Handling**: Proper logging and error handling for message delivery failures

## Acceptance Criteria

- [ ] Confluent.Kafka package installed (version 2.x or later)
- [ ] KafkaSettings configuration class created with:
  - BootstrapServers
  - ClientId
  - MessageTimeoutMs
  - EnableIdempotence
- [ ] KafkaProducer implementing IMessagePublisher with:
  - ProduceAsync method
  - JSON serialization
  - Message key generation
  - Error handling
  - Logging
- [ ] Producer configuration includes:
  - Acks.All for reliability
  - EnableIdempotence = true
  - Retry settings
- [ ] Error and log handlers implemented
- [ ] Proper disposal of Kafka producer (Flush + Dispose)
- [ ] DependencyInjection updated to register Kafka services
- [ ] IMessagePublisher registered as singleton
- [ ] Health check implemented (optional)
- [ ] Comprehensive logging for debugging

## Testing Instructions

```bash
# Build the infrastructure project
dotnet build src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj

# Verify Confluent.Kafka package is installed
cat src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj | grep Confluent.Kafka

# Should show Confluent.Kafka package reference
```

## Handoff

**What the next agents need from this task:**
- **Agent 5 (API Layer)**: Will use DependencyInjection.AddInfrastructure() which registers IMessagePublisher
- **Agent 6 (Docker)**: Needs Kafka container configuration

**Key Files for Reference:**
- `src/CustomerManagement.Infrastructure/DependencyInjection.cs` - Service registration (updated)
- `src/CustomerManagement.Infrastructure/Messaging/Kafka/KafkaSettings.cs` - Configuration model
- `src/CustomerManagement.Infrastructure/Messaging/Kafka/KafkaProducer.cs` - Message publisher implementation

**Configuration Needed in API:**
```json
{
  "KafkaSettings": {
    "BootstrapServers": "kafka:9092",
    "ClientId": "customer-management-api",
    "MessageTimeoutMs": 10000,
    "EnableIdempotence": true
  }
}
```

## Notes

- Kafka producer is thread-safe and registered as singleton
- Messages serialized to JSON with camelCase naming
- Message keys enable partitioning and ordering guarantees
- Idempotence prevents duplicate messages
- Acks.All ensures message durability
- Proper cleanup with Flush and Dispose prevents message loss
- Error handlers provide visibility into Kafka issues
- Health check can be used for readiness probes in Kubernetes
- Topic creation should be handled separately (auto-create or admin scripts)
