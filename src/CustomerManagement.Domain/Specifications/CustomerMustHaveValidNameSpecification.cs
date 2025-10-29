using CustomerManagement.Domain.Entities;

namespace CustomerManagement.Domain.Specifications;

public class CustomerMustHaveValidNameSpecification : CompositeSpecification<Customer>
{
    public override bool IsSatisfiedBy(Customer entity)
    {
        return !string.IsNullOrWhiteSpace(entity.FirstName)
            && !string.IsNullOrWhiteSpace(entity.LastName)
            && entity.FirstName.Length >= 2
            && entity.LastName.Length >= 2;
    }

    public override string GetErrorMessage()
    {
        return "Customer must have valid first and last names (minimum 2 characters each)";
    }
}
