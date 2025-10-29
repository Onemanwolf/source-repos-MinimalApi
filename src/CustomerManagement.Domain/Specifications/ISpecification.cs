namespace CustomerManagement.Domain.Specifications;

public interface ISpecification<T>
{
    bool IsSatisfiedBy(T entity);
    string GetErrorMessage();
}
