using System.Text.Json;
using Confluent.Kafka;

namespace EduHub.MiniApi.Messaging;

/// <summary>Event published after a registration has been saved (topic registration-created).</summary>
public record RegistrationCreated(
    int RegistrationId, int MemberId, string MemberEmail, int CourseId, string CourseTitle, DateTimeOffset OccurredAt);

public interface IRegistrationEventPublisher
{
    Task PublishAsync(RegistrationCreated evt, CancellationToken ct = default);
}

/// <summary>
/// Kafka producer wrapper. Registered as a singleton: one IProducer per process is thread-safe
/// and keeps one TCP connection to the broker instead of opening one per request.
/// </summary>
public sealed class KafkaRegistrationEventPublisher : IRegistrationEventPublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly string _topic;
    private readonly ILogger<KafkaRegistrationEventPublisher> _log;

    public KafkaRegistrationEventPublisher(IConfiguration config, ILogger<KafkaRegistrationEventPublisher> log)
    {
        _log = log;
        _topic = config["Kafka:Topic"] ?? "registration-created";
        var cfg = new ProducerConfig
        {
            BootstrapServers = config["Kafka:BootstrapServers"] ?? "localhost:9092",
            Acks = Acks.All,              // wait until the broker has stored the message
            EnableIdempotence = true,     // producer retries never write the same message twice
            MessageTimeoutMs = 5000,      // give up after 5 s instead of hanging when Kafka is down
        };
        _producer = new ProducerBuilder<string, string>(cfg).Build();
    }

    public async Task PublishAsync(RegistrationCreated evt, CancellationToken ct = default)
    {
        var message = new Message<string, string>
        {
            // Same member -> same partition -> events of one member keep their order.
            Key = evt.MemberId.ToString(),
            Value = JsonSerializer.Serialize(evt, JsonSerializerOptions.Web),
        };
        var result = await _producer.ProduceAsync(_topic, message, ct);
        _log.LogInformation("Published registration {RegistrationId} to {TopicPartitionOffset}",
            evt.RegistrationId, result.TopicPartitionOffset);
    }

    public void Dispose()
    {
        // Deliver anything still buffered before the process exits.
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}
