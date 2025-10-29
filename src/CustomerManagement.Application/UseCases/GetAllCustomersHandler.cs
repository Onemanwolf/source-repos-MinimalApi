using CustomerManagement.Application.Common;
using CustomerManagement.Application.DTOs;
using CustomerManagement.Application.Extensions;
using CustomerManagement.Domain.Repositories;

namespace CustomerManagement.Application.UseCases;

public class GetAllCustomersHandler
{
    private readonly ICustomerRepository _repository;

    public GetAllCustomersHandler(ICustomerRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IEnumerable<CustomerDto>>> HandleAsync(
        CancellationToken cancellationToken = default)
    {
        var customers = await _repository.GetAllAsync(cancellationToken);
        var customerDtos = customers.Select(c => c.ToDto());

        return Result<IEnumerable<CustomerDto>>.Success(customerDtos);
    }
}
