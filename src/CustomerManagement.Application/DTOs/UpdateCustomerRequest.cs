namespace CustomerManagement.Application.DTOs;

public record UpdateCustomerRequest(
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    AddressDto? Address
);
