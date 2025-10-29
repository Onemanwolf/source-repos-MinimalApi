namespace CustomerManagement.Domain.Exceptions;

public class CustomerNotFoundException : DomainException
{
    public CustomerNotFoundException(string customerId)
        : base($"Customer with ID '{customerId}' was not found")
    {
    }
}
