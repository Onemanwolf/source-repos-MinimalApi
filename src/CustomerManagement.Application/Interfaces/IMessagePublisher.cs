using CustomerManagement.Domain.Events;

namespace CustomerManagement.Application.Interfaces;

public interface IMessagePublisher
{
    Task PublishAsync(IEnumerable<DomainEvent> events, CancellationToken cancellationToken = default);
}
