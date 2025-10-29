namespace CustomerManagement.Infrastructure.Kafka.Configuration;

public class KafkaSettings
{
    public string BootstrapServers { get; set; } = string.Empty;
    public string ClientId { get; set; } = "customer-management-api";
    public int MessageTimeoutMs { get; set; } = 10000;
    public bool EnableIdempotence { get; set; } = true;
}
