using CustomerManagement.Application.Common;
using CustomerManagement.Application.DTOs;
using CustomerManagement.Application.Extensions;
using CustomerManagement.Domain.Repositories;

namespace CustomerManagement.Application.UseCases;

public class GetCustomerByIdHandler
{
    private readonly ICustomerRepository _repository;

    public GetCustomerByIdHandler(ICustomerRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<CustomerDto>> HandleAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var customer = await _repository.GetByIdAsync(id, cancellationToken);

        if (customer == null)
            return Result<CustomerDto>.Failure($"Customer with ID '{id}' was not found");

        return Result<CustomerDto>.Success(customer.ToDto());
    }
}
