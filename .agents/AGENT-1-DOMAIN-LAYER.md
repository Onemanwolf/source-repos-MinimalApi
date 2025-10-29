# Agent 1: Solution Structure & Domain Layer

## ⚠️ MANDATORY: Read Standards First

**Before starting this agent, you MUST read and understand:**
📋 **[MASTER-STANDARDS.md](./MASTER-STANDARDS.md)** - Clean Architecture, DDD, and .NET coding standards

This document defines the mandatory standards for:
- Clean Architecture principles and dependency rules
- Domain-Driven Design building blocks (Entities, Value Objects, Aggregates, etc.)
- .NET coding standards and naming conventions
- Layer-specific rules and requirements
- Security standards
- Design patterns (Result, Repository, Factory, Specification)

**All code must comply with these standards.** Violations will be caught in Agent 7 (Quality Control).

---

## Objective
Create the solution structure and implement the Domain Layer following Clean Architecture, Domain-Driven Design (DDD), and the Specification Pattern. The Domain Layer is the core of the application and contains all business logic, entities, value objects, and domain events.

## Context
You are building the foundation of a customer management system. The Domain Layer must be:
- **Independent**: No dependencies on external libraries or frameworks
- **Pure**: Contains only business logic and rules
- **Testable**: Easy to unit test without infrastructure
- **Rich**: Domain entities with behavior, not anemic data models

## Dependencies
**None** - This task can start immediately as it's the foundation layer.

## Detailed Tasks

### Step 1: Create Solution and Project Structure
```bash
# Create solution
dotnet new sln -n CustomerManagement

# Create Domain project (Class Library)
dotnet new classlib -n CustomerManagement.Domain -o src/CustomerManagement.Domain
dotnet sln add src/CustomerManagement.Domain/CustomerManagement.Domain.csproj

# Remove default Class1.cs
rm src/CustomerManagement.Domain/Class1.cs
```

### Step 2: Create Domain Folder Structure
Create the following folder structure inside `src/CustomerManagement.Domain/`:
```
CustomerManagement.Domain/
├── Entities/
├── ValueObjects/
├── Events/
├── Specifications/
├── Repositories/
└── Exceptions/
```

### Step 3: Implement Base Domain Classes

#### 3.1 Create Base Entity
**File**: `src/CustomerManagement.Domain/Entities/Entity.cs`
```csharp
namespace CustomerManagement.Domain.Entities;

public abstract class Entity
{
    public string Id { get; protected set; } = Guid.NewGuid().ToString();
    public DateTime CreatedAt { get; protected set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; protected set; }

    protected void MarkAsModified()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}
```

#### 3.2 Create Domain Event Base
**File**: `src/CustomerManagement.Domain/Events/DomainEvent.cs`
```csharp
namespace CustomerManagement.Domain.Events;

public abstract class DomainEvent
{
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
    public string EventId { get; } = Guid.NewGuid().ToString();
}
```

### Step 4: Implement Value Objects

#### 4.1 Email Value Object
**File**: `src/CustomerManagement.Domain/ValueObjects/Email.cs`
```csharp
using System.Text.RegularExpressions;

namespace CustomerManagement.Domain.ValueObjects;

public class Email
{
    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public string Value { get; private set; }

    private Email(string value)
    {
        Value = value;
    }

    public static Email Create(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email cannot be empty", nameof(email));

        if (!EmailRegex.IsMatch(email))
            throw new ArgumentException("Invalid email format", nameof(email));

        return new Email(email.ToLowerInvariant());
    }

    public override string ToString() => Value;

    public override bool Equals(object? obj)
    {
        if (obj is Email other)
            return Value == other.Value;
        return false;
    }

    public override int GetHashCode() => Value.GetHashCode();
}
```

#### 4.2 PhoneNumber Value Object
**File**: `src/CustomerManagement.Domain/ValueObjects/PhoneNumber.cs`
```csharp
using System.Text.RegularExpressions;

namespace CustomerManagement.Domain.ValueObjects;

public class PhoneNumber
{
    private static readonly Regex PhoneRegex = new(
        @"^\+?[1-9]\d{1,14}$",
        RegexOptions.Compiled);

    public string Value { get; private set; }

    private PhoneNumber(string value)
    {
        Value = value;
    }

    public static PhoneNumber Create(string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new ArgumentException("Phone number cannot be empty", nameof(phoneNumber));

        var cleaned = Regex.Replace(phoneNumber, @"[\s\-\(\)]", "");

        if (!PhoneRegex.IsMatch(cleaned))
            throw new ArgumentException("Invalid phone number format", nameof(phoneNumber));

        return new PhoneNumber(cleaned);
    }

    public override string ToString() => Value;

    public override bool Equals(object? obj)
    {
        if (obj is PhoneNumber other)
            return Value == other.Value;
        return false;
    }

    public override int GetHashCode() => Value.GetHashCode();
}
```

#### 4.3 Address Value Object
**File**: `src/CustomerManagement.Domain/ValueObjects/Address.cs`
```csharp
namespace CustomerManagement.Domain.ValueObjects;

public class Address
{
    public string Street { get; private set; }
    public string City { get; private set; }
    public string State { get; private set; }
    public string ZipCode { get; private set; }
    public string Country { get; private set; }

    private Address(string street, string city, string state, string zipCode, string country)
    {
        Street = street;
        City = city;
        State = state;
        ZipCode = zipCode;
        Country = country;
    }

    public static Address Create(string street, string city, string state, string zipCode, string country)
    {
        if (string.IsNullOrWhiteSpace(street))
            throw new ArgumentException("Street cannot be empty", nameof(street));
        if (string.IsNullOrWhiteSpace(city))
            throw new ArgumentException("City cannot be empty", nameof(city));
        if (string.IsNullOrWhiteSpace(country))
            throw new ArgumentException("Country cannot be empty", nameof(country));

        return new Address(street, city, state ?? string.Empty, zipCode ?? string.Empty, country);
    }

    public override string ToString() => $"{Street}, {City}, {State} {ZipCode}, {Country}";
}
```

### Step 5: Implement Customer Entity (Aggregate Root)

**File**: `src/CustomerManagement.Domain/Entities/Customer.cs`
```csharp
using CustomerManagement.Domain.Events;
using CustomerManagement.Domain.ValueObjects;

namespace CustomerManagement.Domain.Entities;

public class Customer : Entity
{
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public Email Email { get; private set; }
    public PhoneNumber? PhoneNumber { get; private set; }
    public Address? Address { get; private set; }
    public bool IsActive { get; private set; }

    private readonly List<DomainEvent> _domainEvents = new();
    public IReadOnlyCollection<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for EF/MongoDB
    private Customer() { }

    private Customer(string firstName, string lastName, Email email, PhoneNumber? phoneNumber, Address? address)
    {
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        PhoneNumber = phoneNumber;
        Address = address;
        IsActive = true;
    }

    public static Customer Create(string firstName, string lastName, Email email, PhoneNumber? phoneNumber = null, Address? address = null)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name cannot be empty", nameof(firstName));

        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Last name cannot be empty", nameof(lastName));

        var customer = new Customer(firstName, lastName, email, phoneNumber, address);
        customer.AddDomainEvent(new CustomerCreatedEvent(customer.Id, customer.Email.Value, $"{customer.FirstName} {customer.LastName}"));

        return customer;
    }

    public void Update(string firstName, string lastName, Email email, PhoneNumber? phoneNumber, Address? address)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name cannot be empty", nameof(firstName));

        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Last name cannot be empty", nameof(lastName));

        FirstName = firstName;
        LastName = lastName;
        Email = email;
        PhoneNumber = phoneNumber;
        Address = address;
        MarkAsModified();
    }

    public void Deactivate()
    {
        IsActive = false;
        MarkAsModified();
    }

    public void Activate()
    {
        IsActive = true;
        MarkAsModified();
    }

    private void AddDomainEvent(DomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    public string GetFullName() => $"{FirstName} {LastName}";
}
```

### Step 6: Implement Domain Events

**File**: `src/CustomerManagement.Domain/Events/CustomerCreatedEvent.cs`
```csharp
namespace CustomerManagement.Domain.Events;

public class CustomerCreatedEvent : DomainEvent
{
    public string CustomerId { get; }
    public string Email { get; }
    public string FullName { get; }

    public CustomerCreatedEvent(string customerId, string email, string fullName)
    {
        CustomerId = customerId;
        Email = email;
        FullName = fullName;
    }
}
```

### Step 7: Implement Specification Pattern

#### 7.1 Specification Interface
**File**: `src/CustomerManagement.Domain/Specifications/ISpecification.cs`
```csharp
namespace CustomerManagement.Domain.Specifications;

public interface ISpecification<T>
{
    bool IsSatisfiedBy(T entity);
    string GetErrorMessage();
}
```

#### 7.2 Composite Specification Base
**File**: `src/CustomerManagement.Domain/Specifications/CompositeSpecification.cs`
```csharp
namespace CustomerManagement.Domain.Specifications;

public abstract class CompositeSpecification<T> : ISpecification<T>
{
    public abstract bool IsSatisfiedBy(T entity);
    public abstract string GetErrorMessage();

    public ISpecification<T> And(ISpecification<T> other)
    {
        return new AndSpecification<T>(this, other);
    }

    public ISpecification<T> Or(ISpecification<T> other)
    {
        return new OrSpecification<T>(this, other);
    }
}

public class AndSpecification<T> : CompositeSpecification<T>
{
    private readonly ISpecification<T> _left;
    private readonly ISpecification<T> _right;

    public AndSpecification(ISpecification<T> left, ISpecification<T> right)
    {
        _left = left;
        _right = right;
    }

    public override bool IsSatisfiedBy(T entity)
    {
        return _left.IsSatisfiedBy(entity) && _right.IsSatisfiedBy(entity);
    }

    public override string GetErrorMessage()
    {
        return $"{_left.GetErrorMessage()}; {_right.GetErrorMessage()}";
    }
}

public class OrSpecification<T> : CompositeSpecification<T>
{
    private readonly ISpecification<T> _left;
    private readonly ISpecification<T> _right;

    public OrSpecification(ISpecification<T> left, ISpecification<T> right)
    {
        _left = left;
        _right = right;
    }

    public override bool IsSatisfiedBy(T entity)
    {
        return _left.IsSatisfiedBy(entity) || _right.IsSatisfiedBy(entity);
    }

    public override string GetErrorMessage()
    {
        return $"{_left.GetErrorMessage()} OR {_right.GetErrorMessage()}";
    }
}
```

#### 7.3 Customer Validation Specifications
**File**: `src/CustomerManagement.Domain/Specifications/CustomerMustHaveValidNameSpecification.cs`
```csharp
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
```

**File**: `src/CustomerManagement.Domain/Specifications/CustomerMustBeActiveSpecification.cs`
```csharp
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
```

### Step 8: Implement Repository Interface

**File**: `src/CustomerManagement.Domain/Repositories/ICustomerRepository.cs`
```csharp
using CustomerManagement.Domain.Entities;

namespace CustomerManagement.Domain.Repositories;

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Customer>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Customer?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task AddAsync(Customer customer, CancellationToken cancellationToken = default);
    Task UpdateAsync(Customer customer, CancellationToken cancellationToken = default);
    Task DeleteAsync(string id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string id, CancellationToken cancellationToken = default);
}
```

### Step 9: Implement Domain Exceptions

**File**: `src/CustomerManagement.Domain/Exceptions/DomainException.cs`
```csharp
namespace CustomerManagement.Domain.Exceptions;

public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }

    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
```

**File**: `src/CustomerManagement.Domain/Exceptions/CustomerNotFoundException.cs`
```csharp
namespace CustomerManagement.Domain.Exceptions;

public class CustomerNotFoundException : DomainException
{
    public CustomerNotFoundException(string customerId)
        : base($"Customer with ID '{customerId}' was not found")
    {
    }
}
```

## Technical Requirements

1. **Target Framework**: .NET 8.0
2. **Project Type**: Class Library
3. **No External Dependencies**: Domain layer must have ZERO NuGet packages
4. **Nullable Reference Types**: Enabled
5. **Implicit Usings**: Enabled
6. **Language Version**: Latest

## Acceptance Criteria

- [ ] Solution file `CustomerManagement.sln` created
- [ ] Domain project builds successfully without errors
- [ ] All folder structure created as specified
- [ ] Base `Entity` class implemented with Id, CreatedAt, UpdatedAt
- [ ] `DomainEvent` base class implemented
- [ ] Three value objects implemented: `Email`, `PhoneNumber`, `Address`
- [ ] `Customer` entity implemented as aggregate root with:
  - Factory method `Create()`
  - Business logic for Update, Activate, Deactivate
  - Domain events collection
  - Private setters for properties
- [ ] `CustomerCreatedEvent` domain event implemented
- [ ] Specification pattern fully implemented:
  - `ISpecification<T>` interface
  - `CompositeSpecification<T>` base class
  - `AndSpecification` and `OrSpecification`
  - At least 2 customer specifications
- [ ] `ICustomerRepository` interface defined
- [ ] Domain exceptions implemented
- [ ] No dependencies on external libraries (check .csproj)
- [ ] All classes in proper namespaces
- [ ] Clean code principles followed (meaningful names, single responsibility)

## Testing Instructions

Run these commands to verify your implementation:
```bash
# Build the solution
dotnet build

# Verify no external dependencies in Domain project
cat src/CustomerManagement.Domain/CustomerManagement.Domain.csproj | grep PackageReference

# The above should return nothing - Domain must be pure
```

## Handoff

**What the next agents need from this task:**
- **Agent 2 (Application Layer)**: Will reference domain entities, value objects, events, and repository interfaces
- **Agent 3 (MongoDB Infrastructure)**: Will implement `ICustomerRepository` interface
- **Agent 4 (Kafka Infrastructure)**: Will publish `CustomerCreatedEvent` domain events

**Key Files for Reference:**
- `src/CustomerManagement.Domain/Entities/Customer.cs` - Aggregate root
- `src/CustomerManagement.Domain/Repositories/ICustomerRepository.cs` - Repository contract
- `src/CustomerManagement.Domain/Events/CustomerCreatedEvent.cs` - Event to publish
- `src/CustomerManagement.Domain/ValueObjects/*.cs` - Value objects for DTOs

## Notes

- Keep the domain layer pure - no infrastructure concerns
- All business rules and validation belong here
- Value objects ensure type safety and validation
- Specifications encapsulate complex business rules
- Domain events enable loose coupling for cross-cutting concerns
