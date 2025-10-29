using CustomerManagement.Application.Common;
using CustomerManagement.Domain.Repositories;

namespace CustomerManagement.Application.UseCases;

public class DeleteCustomerHandler
{
    private readonly ICustomerRepository _repository;

    public DeleteCustomerHandler(ICustomerRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result> HandleAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var exists = await _repository.ExistsAsync(id, cancellationToken);
        if (!exists)
            return Result.Failure($"Customer with ID '{id}' was not found");

        await _repository.DeleteAsync(id, cancellationToken);

        return Result.Success();
    }
}
