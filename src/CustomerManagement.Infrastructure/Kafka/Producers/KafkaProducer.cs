using Confluent.Kafka;
using CustomerManagement.Application.Interfaces;
using CustomerManagement.Domain.Events;
using CustomerManagement.Infrastructure.Kafka.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CustomerManagement.Infrastructure.Kafka.Producers;

public class KafkaProducer : IMessagePublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaProducer> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public KafkaProducer(IOptions<KafkaSettings> settings, ILogger<KafkaProducer> logger)
    {
        _logger = logger;

        var config = new ProducerConfig
        {
            BootstrapServers = settings.Value.BootstrapServers,
            ClientId = settings.Value.ClientId,
            MessageTimeoutMs = settings.Value.MessageTimeoutMs,
            EnableIdempotence = settings.Value.EnableIdempotence,
            Acks = Acks.All,
            MaxInFlight = 1
        };

        _producer = new ProducerBuilder<string, string>(config)
            .SetErrorHandler((_, error) =>
            {
                _logger.LogError("Kafka error: {Error}", error.Reason);
            })
            .Build();

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
    }

    public async Task PublishAsync(IEnumerable<DomainEvent> events, CancellationToken cancellationToken = default)
    {
        foreach (var domainEvent in events)
        {
            try
            {
                var eventJson = JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), _jsonOptions);
                var message = new Message<string, string>
                {
                    Key = GetMessageKey(domainEvent),
                    Value = eventJson
                };

                var result = await _producer.ProduceAsync("customer-events", message, cancellationToken);

                _logger.LogInformation(
                    "Event {EventType} published to topic {Topic}, partition {Partition}, offset {Offset}",
                    domainEvent.GetType().Name,
                    result.Topic,
                    result.Partition.Value,
                    result.Offset.Value
                );
            }
            catch (ProduceException<string, string> ex)
            {
                _logger.LogError(ex, "Error publishing event {EventType}", domainEvent.GetType().Name);
                throw;
            }
        }
    }

    private string GetMessageKey(DomainEvent domainEvent)
    {
        // Use EventId as key for partitioning
        if (domainEvent is CustomerCreatedEvent customerCreated)
        {
            return customerCreated.CustomerId;
        }

        return domainEvent.EventId;
    }

    public void Dispose()
    {
        _producer?.Flush(TimeSpan.FromSeconds(10));
        _producer?.Dispose();
    }
}
