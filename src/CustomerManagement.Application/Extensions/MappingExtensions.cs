using CustomerManagement.Application.DTOs;
using CustomerManagement.Domain.Entities;
using CustomerManagement.Domain.ValueObjects;

namespace CustomerManagement.Application.Extensions;

public static class MappingExtensions
{
    public static CustomerDto ToDto(this Customer customer)
    {
        return new CustomerDto(
            customer.Id,
            customer.FirstName,
            customer.LastName,
            customer.Email.Value,
            customer.PhoneNumber?.Value,
            customer.Address?.ToDto(),
            customer.IsActive,
            customer.CreatedAt
        );
    }

    public static AddressDto? ToDto(this Address? address)
    {
        if (address == null) return null;

        return new AddressDto(
            address.Street,
            address.City,
            address.State,
            address.ZipCode,
            address.Country
        );
    }

    public static Email ToEmail(this string emailString)
    {
        return Email.Create(emailString);
    }

    public static PhoneNumber? ToPhoneNumber(this string? phoneNumberString)
    {
        return string.IsNullOrWhiteSpace(phoneNumberString)
            ? null
            : PhoneNumber.Create(phoneNumberString);
    }

    public static Address? ToAddress(this AddressDto? addressDto)
    {
        if (addressDto == null) return null;

        return Address.Create(
            addressDto.Street,
            addressDto.City,
            addressDto.State,
            addressDto.ZipCode,
            addressDto.Country
        );
    }
}
