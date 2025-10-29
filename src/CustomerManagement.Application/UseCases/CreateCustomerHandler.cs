using CustomerManagement.Application.Common;
using CustomerManagement.Application.DTOs;
using CustomerManagement.Application.Extensions;
using CustomerManagement.Application.Interfaces;
using CustomerManagement.Domain.Entities;
using CustomerManagement.Domain.Repositories;

namespace CustomerManagement.Application.UseCases;

public class CreateCustomerHandler
{
    private readonly ICustomerRepository _repository;
    private readonly IMessagePublisher _messagePublisher;

    public CreateCustomerHandler(ICustomerRepository repository, IMessagePublisher messagePublisher)
    {
        _repository = repository;
        _messagePublisher = messagePublisher;
    }

    public async Task<Result<CustomerDto>> HandleAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Check if email already exists
            var existing = await _repository.GetByEmailAsync(request.Email, cancellationToken);
            if (existing != null)
                return Result<CustomerDto>.Failure("A customer with this email already exists");

            // Create value objects
            var email = request.Email.ToEmail();
            var phoneNumber = request.PhoneNumber.ToPhoneNumber();
            var address = request.Address.ToAddress();

            // Create customer entity
            var customer = Customer.Create(
                request.FirstName,
                request.LastName,
                email,
                phoneNumber,
                address
            );

            // Persist
            await _repository.AddAsync(customer, cancellationToken);

            // Publish domain events
            await _messagePublisher.PublishAsync(customer.DomainEvents, cancellationToken);
            customer.ClearDomainEvents();

            return Result<CustomerDto>.Success(customer.ToDto());
        }
        catch (ArgumentException ex)
        {
            return Result<CustomerDto>.Failure(ex.Message);
        }
    }
}
