namespace CustomerManagement.Application.DTOs;

public record CustomerDto(
    string Id,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    AddressDto? Address,
    bool IsActive,
    DateTime CreatedAt
);
