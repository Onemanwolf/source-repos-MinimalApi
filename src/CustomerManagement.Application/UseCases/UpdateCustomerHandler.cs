using CustomerManagement.Application.Common;
using CustomerManagement.Application.DTOs;
using CustomerManagement.Application.Extensions;
using CustomerManagement.Domain.Repositories;

namespace CustomerManagement.Application.UseCases;

public class UpdateCustomerHandler
{
    private readonly ICustomerRepository _repository;

    public UpdateCustomerHandler(ICustomerRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<CustomerDto>> HandleAsync(
        string id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var customer = await _repository.GetByIdAsync(id, cancellationToken);
            if (customer == null)
                return Result<CustomerDto>.Failure($"Customer with ID '{id}' was not found");

            // Create value objects
            var email = request.Email.ToEmail();
            var phoneNumber = request.PhoneNumber.ToPhoneNumber();
            var address = request.Address.ToAddress();

            // Update customer
            customer.Update(
                request.FirstName,
                request.LastName,
                email,
                phoneNumber,
                address
            );

            // Persist
            await _repository.UpdateAsync(customer, cancellationToken);

            return Result<CustomerDto>.Success(customer.ToDto());
        }
        catch (ArgumentException ex)
        {
            return Result<CustomerDto>.Failure(ex.Message);
        }
    }
}
