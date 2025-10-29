using CustomerManagement.Application.Common;
using CustomerManagement.Application.DTOs;
using CustomerManagement.Application.Interfaces;
using CustomerManagement.Application.UseCases;

namespace CustomerManagement.Application.Services;

public class CustomerService : ICustomerService
{
    private readonly CreateCustomerHandler _createHandler;
    private readonly GetCustomerByIdHandler _getByIdHandler;
    private readonly GetAllCustomersHandler _getAllHandler;
    private readonly UpdateCustomerHandler _updateHandler;
    private readonly DeleteCustomerHandler _deleteHandler;

    public CustomerService(
        CreateCustomerHandler createHandler,
        GetCustomerByIdHandler getByIdHandler,
        GetAllCustomersHandler getAllHandler,
        UpdateCustomerHandler updateHandler,
        DeleteCustomerHandler deleteHandler)
    {
        _createHandler = createHandler;
        _getByIdHandler = getByIdHandler;
        _getAllHandler = getAllHandler;
        _updateHandler = updateHandler;
        _deleteHandler = deleteHandler;
    }

    public Task<Result<CustomerDto>> CreateCustomerAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        return _createHandler.HandleAsync(request, cancellationToken);
    }

    public Task<Result<CustomerDto>> GetCustomerByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _getByIdHandler.HandleAsync(id, cancellationToken);
    }

    public Task<Result<IEnumerable<CustomerDto>>> GetAllCustomersAsync(
        CancellationToken cancellationToken = default)
    {
        return _getAllHandler.HandleAsync(cancellationToken);
    }

    public Task<Result<CustomerDto>> UpdateCustomerAsync(
        string id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        return _updateHandler.HandleAsync(id, request, cancellationToken);
    }

    public Task<Result> DeleteCustomerAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _deleteHandler.HandleAsync(id, cancellationToken);
    }
}
