using CustomerManagement.Domain.Entities;

namespace CustomerManagement.Domain.Specifications;

public class CustomerMustBeActiveSpecification : CompositeSpecification<Customer>
{
    public override bool IsSatisfiedBy(Customer entity)
    {
        return entity.IsActive;
    }

    public override string GetErrorMessage()
    {
        return "Customer must be active";
    }
}
