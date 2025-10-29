using CustomerManagement.Domain.Events;
using CustomerManagement.Domain.ValueObjects;

namespace CustomerManagement.Domain.Entities;

public class Customer : Entity
{
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public Email Email { get; private set; }
    public PhoneNumber? PhoneNumber { get; private set; }
    public Address? Address { get; private set; }
    public bool IsActive { get; private set; }

    private readonly List<DomainEvent> _domainEvents = new();
    public IReadOnlyCollection<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for persistence
    private Customer()
    {
        FirstName = string.Empty;
        LastName = string.Empty;
        Email = null!;
    }

    private Customer(string firstName, string lastName, Email email, PhoneNumber? phoneNumber, Address? address)
    {
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        PhoneNumber = phoneNumber;
        Address = address;
        IsActive = true;
    }

    public static Customer Create(string firstName, string lastName, Email email, PhoneNumber? phoneNumber = null, Address? address = null)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name cannot be empty", nameof(firstName));

        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Last name cannot be empty", nameof(lastName));

        var customer = new Customer(firstName, lastName, email, phoneNumber, address);
        customer.AddDomainEvent(new CustomerCreatedEvent(customer.Id, customer.Email.Value, $"{customer.FirstName} {customer.LastName}"));

        return customer;
    }

    public void Update(string firstName, string lastName, Email email, PhoneNumber? phoneNumber, Address? address)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name cannot be empty", nameof(firstName));

        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Last name cannot be empty", nameof(lastName));

        FirstName = firstName;
        LastName = lastName;
        Email = email;
        PhoneNumber = phoneNumber;
        Address = address;
        MarkAsModified();
    }

    public void Deactivate()
    {
        IsActive = false;
        MarkAsModified();
    }

    public void Activate()
    {
        IsActive = true;
        MarkAsModified();
    }

    private void AddDomainEvent(DomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    public string GetFullName() => $"{FirstName} {LastName}";
}
