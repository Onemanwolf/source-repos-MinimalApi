namespace CustomerManagement.Domain.Events;

public class CustomerCreatedEvent : DomainEvent
{
    public string CustomerId { get; }
    public string Email { get; }
    public string FullName { get; }

    public CustomerCreatedEvent(string customerId, string email, string fullName)
    {
        CustomerId = customerId;
        Email = email;
        FullName = fullName;
    }
}
