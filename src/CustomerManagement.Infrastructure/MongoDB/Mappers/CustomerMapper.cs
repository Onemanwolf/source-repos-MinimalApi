using CustomerManagement.Domain.Entities;
using CustomerManagement.Domain.ValueObjects;
using CustomerManagement.Infrastructure.MongoDB.Documents;
using System.Reflection;

namespace CustomerManagement.Infrastructure.MongoDB.Mappers;

public static class CustomerMapper
{
    public static CustomerDocument ToDocument(Customer customer)
    {
        return new CustomerDocument
        {
            Id = customer.Id,
            FirstName = customer.FirstName,
            LastName = customer.LastName,
            Email = customer.Email.Value,
            PhoneNumber = customer.PhoneNumber?.Value,
            Address = customer.Address != null ? new AddressDocument
            {
                Street = customer.Address.Street,
                City = customer.Address.City,
                State = customer.Address.State,
                ZipCode = customer.Address.ZipCode,
                Country = customer.Address.Country
            } : null,
            IsActive = customer.IsActive,
            CreatedAt = customer.CreatedAt,
            UpdatedAt = customer.UpdatedAt
        };
    }

    public static Customer ToDomain(CustomerDocument document)
    {
        var email = Email.Create(document.Email);
        var phoneNumber = !string.IsNullOrWhiteSpace(document.PhoneNumber)
            ? PhoneNumber.Create(document.PhoneNumber)
            : null;
        var address = document.Address != null
            ? Address.Create(
                document.Address.Street,
                document.Address.City,
                document.Address.State,
                document.Address.ZipCode,
                document.Address.Country)
            : null;

        var customer = Customer.Create(
            document.FirstName,
            document.LastName,
            email,
            phoneNumber,
            address
        );

        // Use reflection to set Id, CreatedAt, UpdatedAt, and IsActive
        SetPrivateProperty(customer, nameof(Customer.Id), document.Id);
        SetPrivateProperty(customer, nameof(Customer.CreatedAt), document.CreatedAt);
        SetPrivateProperty(customer, nameof(Customer.UpdatedAt), document.UpdatedAt);
        SetPrivateProperty(customer, nameof(Customer.IsActive), document.IsActive);

        // Clear domain events from factory method
        customer.ClearDomainEvents();

        return customer;
    }

    private static void SetPrivateProperty(object obj, string propertyName, object value)
    {
        var property = obj.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        if (property != null && property.CanWrite)
        {
            property.SetValue(obj, value);
        }
        else
        {
            var field = obj.GetType().GetField($"<{propertyName}>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);
            field?.SetValue(obj, value);
        }
    }
}
