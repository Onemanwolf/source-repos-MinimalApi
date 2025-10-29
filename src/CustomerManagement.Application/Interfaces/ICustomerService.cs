using CustomerManagement.Application.Common;
using CustomerManagement.Application.DTOs;

namespace CustomerManagement.Application.Interfaces;

public interface ICustomerService
{
    Task<Result<CustomerDto>> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default);
    Task<Result<CustomerDto>> GetCustomerByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<Result<IEnumerable<CustomerDto>>> GetAllCustomersAsync(CancellationToken cancellationToken = default);
    Task<Result<CustomerDto>> UpdateCustomerAsync(string id, UpdateCustomerRequest request, CancellationToken cancellationToken = default);
    Task<Result> DeleteCustomerAsync(string id, CancellationToken cancellationToken = default);
}
