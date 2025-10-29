namespace CustomerManagement.Application.DTOs;

public record CreateCustomerRequest(
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    AddressDto? Address
);
