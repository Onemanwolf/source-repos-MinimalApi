# Agent 2: Application Layer

## ⚠️ MANDATORY: Read Standards First

**Before starting this agent, you MUST read and understand:**
📋 **[MASTER-STANDARDS.md](./MASTER-STANDARDS.md)** - Clean Architecture, DDD, and .NET coding standards

This document defines the mandatory standards for:
- Clean Architecture principles and dependency rules
- Application Layer requirements (DTOs, Result Pattern, Use Cases)
- .NET coding standards and naming conventions
- Design patterns (Result, Mapper)
- Security and error handling standards

**All code must comply with these standards.** Violations will be caught in Agent 7 (Quality Control).

---

## Objective
Implement the Application Layer containing DTOs, Use Cases, Command/Query handlers, and service interfaces. This layer orchestrates domain logic and defines the application's use cases without containing business rules.

## Context
The Application Layer sits between the Domain and Infrastructure layers. It:
- **Orchestrates**: Coordinates domain objects to perform use cases
- **Transforms**: Maps between domain entities and DTOs
- **Defines Contracts**: Interfaces for external services
- **No Business Logic**: Delegates all business rules to domain layer

## Dependencies
**Requires Agent 1 Complete**: Needs domain entities, value objects, events, and repository interfaces.

## Detailed Tasks

### Step 1: Create Application Project
```bash
# Create Application project (Class Library)
dotnet new classlib -n CustomerManagement.Application -o src/CustomerManagement.Application
dotnet sln add src/CustomerManagement.Application/CustomerManagement.Application.csproj

# Add reference to Domain project
dotnet add src/CustomerManagement.Application/CustomerManagement.Application.csproj reference src/CustomerManagement.Domain/CustomerManagement.Domain.csproj

# Remove default Class1.cs
rm src/CustomerManagement.Application/Class1.cs
```

### Step 2: Create Application Folder Structure
Create the following folder structure inside `src/CustomerManagement.Application/`:
```
CustomerManagement.Application/
├── DTOs/
├── UseCases/
│   ├── CreateCustomer/
│   ├── UpdateCustomer/
│   ├── DeleteCustomer/
│   ├── GetCustomer/
│   └── GetAllCustomers/
├── Interfaces/
├── Mappings/
└── Common/
```

### Step 3: Implement DTOs

#### 3.1 Customer Response DTO
**File**: `src/CustomerManagement.Application/DTOs/CustomerDto.cs`
```csharp
namespace CustomerManagement.Application.DTOs;

public class CustomerDto
{
    public string Id { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public AddressDto? Address { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class AddressDto
{
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
}
```

#### 3.2 Create Customer Request DTO
**File**: `src/CustomerManagement.Application/DTOs/CreateCustomerRequest.cs`
```csharp
namespace CustomerManagement.Application.DTOs;

public class CreateCustomerRequest
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public CreateAddressRequest? Address { get; set; }
}

public class CreateAddressRequest
{
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
}
```

#### 3.3 Update Customer Request DTO
**File**: `src/CustomerManagement.Application/DTOs/UpdateCustomerRequest.cs`
```csharp
namespace CustomerManagement.Application.DTOs;

public class UpdateCustomerRequest
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public CreateAddressRequest? Address { get; set; }
}
```

### Step 4: Implement Common Result Pattern

**File**: `src/CustomerManagement.Application/Common/Result.cs`
```csharp
namespace CustomerManagement.Application.Common;

public class Result<T>
{
    public bool IsSuccess { get; private set; }
    public T? Data { get; private set; }
    public string? ErrorMessage { get; private set; }

    private Result(bool isSuccess, T? data, string? errorMessage)
    {
        IsSuccess = isSuccess;
        Data = data;
        ErrorMessage = errorMessage;
    }

    public static Result<T> Success(T data) => new(true, data, null);
    public static Result<T> Failure(string errorMessage) => new(false, default, errorMessage);
}

public class Result
{
    public bool IsSuccess { get; private set; }
    public string? ErrorMessage { get; private set; }

    private Result(bool isSuccess, string? errorMessage)
    {
        IsSuccess = isSuccess;
        ErrorMessage = errorMessage;
    }

    public static Result Success() => new(true, null);
    public static Result Failure(string errorMessage) => new(false, errorMessage);
}
```

### Step 5: Implement Service Interfaces

**File**: `src/CustomerManagement.Application/Interfaces/IMessagePublisher.cs`
```csharp
namespace CustomerManagement.Application.Interfaces;

public interface IMessagePublisher
{
    Task PublishAsync<T>(string topic, T message, CancellationToken cancellationToken = default) where T : class;
}
```

**File**: `src/CustomerManagement.Application/Interfaces/ICustomerService.cs`
```csharp
using CustomerManagement.Application.Common;
using CustomerManagement.Application.DTOs;

namespace CustomerManagement.Application.Interfaces;

public interface ICustomerService
{
    Task<Result<CustomerDto>> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default);
    Task<Result<CustomerDto>> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<Result<IEnumerable<CustomerDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Result<CustomerDto>> UpdateAsync(string id, UpdateCustomerRequest request, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(string id, CancellationToken cancellationToken = default);
}
```

### Step 6: Implement Mapping Extensions

**File**: `src/CustomerManagement.Application/Mappings/CustomerMappings.cs`
```csharp
using CustomerManagement.Application.DTOs;
using CustomerManagement.Domain.Entities;
using CustomerManagement.Domain.ValueObjects;

namespace CustomerManagement.Application.Mappings;

public static class CustomerMappings
{
    public static CustomerDto ToDto(this Customer customer)
    {
        return new CustomerDto
        {
            Id = customer.Id,
            FirstName = customer.FirstName,
            LastName = customer.LastName,
            Email = customer.Email.Value,
            PhoneNumber = customer.PhoneNumber?.Value,
            Address = customer.Address?.ToDto(),
            IsActive = customer.IsActive,
            CreatedAt = customer.CreatedAt,
            UpdatedAt = customer.UpdatedAt
        };
    }

    public static AddressDto? ToDto(this Address? address)
    {
        if (address == null) return null;

        return new AddressDto
        {
            Street = address.Street,
            City = address.City,
            State = address.State,
            ZipCode = address.ZipCode,
            Country = address.Country
        };
    }

    public static Email ToEmail(this string email)
    {
        return Email.Create(email);
    }

    public static PhoneNumber? ToPhoneNumber(this string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber)) return null;
        return PhoneNumber.Create(phoneNumber);
    }

    public static Address? ToAddress(this CreateAddressRequest? request)
    {
        if (request == null) return null;

        return Address.Create(
            request.Street,
            request.City,
            request.State,
            request.ZipCode,
            request.Country
        );
    }
}
```

### Step 7: Implement Use Cases

#### 7.1 Create Customer Use Case
**File**: `src/CustomerManagement.Application/UseCases/CreateCustomer/CreateCustomerHandler.cs`
```csharp
using CustomerManagement.Application.Common;
using CustomerManagement.Application.DTOs;
using CustomerManagement.Application.Interfaces;
using CustomerManagement.Application.Mappings;
using CustomerManagement.Domain.Entities;
using CustomerManagement.Domain.Repositories;

namespace CustomerManagement.Application.UseCases.CreateCustomer;

public class CreateCustomerHandler
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IMessagePublisher _messagePublisher;

    public CreateCustomerHandler(
        ICustomerRepository customerRepository,
        IMessagePublisher messagePublisher)
    {
        _customerRepository = customerRepository;
        _messagePublisher = messagePublisher;
    }

    public async Task<Result<CustomerDto>> HandleAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Check if customer with email already exists
            var existingCustomer = await _customerRepository.GetByEmailAsync(request.Email, cancellationToken);
            if (existingCustomer != null)
            {
                return Result<CustomerDto>.Failure($"Customer with email '{request.Email}' already exists");
            }

            // Create value objects
            var email = request.Email.ToEmail();
            var phoneNumber = request.PhoneNumber.ToPhoneNumber();
            var address = request.Address.ToAddress();

            // Create customer entity using factory method
            var customer = Customer.Create(
                request.FirstName,
                request.LastName,
                email,
                phoneNumber,
                address
            );

            // Save to repository
            await _customerRepository.AddAsync(customer, cancellationToken);

            // Publish domain events to Kafka
            foreach (var domainEvent in customer.DomainEvents)
            {
                await _messagePublisher.PublishAsync("customer-events", domainEvent, cancellationToken);
            }

            customer.ClearDomainEvents();

            return Result<CustomerDto>.Success(customer.ToDto());
        }
        catch (ArgumentException ex)
        {
            return Result<CustomerDto>.Failure(ex.Message);
        }
        catch (Exception ex)
        {
            return Result<CustomerDto>.Failure($"An error occurred while creating customer: {ex.Message}");
        }
    }
}
```

#### 7.2 Get Customer By Id Use Case
**File**: `src/CustomerManagement.Application/UseCases/GetCustomer/GetCustomerByIdHandler.cs`
```csharp
using CustomerManagement.Application.Common;
using CustomerManagement.Application.DTOs;
using CustomerManagement.Application.Mappings;
using CustomerManagement.Domain.Repositories;

namespace CustomerManagement.Application.UseCases.GetCustomer;

public class GetCustomerByIdHandler
{
    private readonly ICustomerRepository _customerRepository;

    public GetCustomerByIdHandler(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task<Result<CustomerDto>> HandleAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var customer = await _customerRepository.GetByIdAsync(id, cancellationToken);

            if (customer == null)
            {
                return Result<CustomerDto>.Failure($"Customer with ID '{id}' not found");
            }

            return Result<CustomerDto>.Success(customer.ToDto());
        }
        catch (Exception ex)
        {
            return Result<CustomerDto>.Failure($"An error occurred while retrieving customer: {ex.Message}");
        }
    }
}
```

#### 7.3 Get All Customers Use Case
**File**: `src/CustomerManagement.Application/UseCases/GetAllCustomers/GetAllCustomersHandler.cs`
```csharp
using CustomerManagement.Application.Common;
using CustomerManagement.Application.DTOs;
using CustomerManagement.Application.Mappings;
using CustomerManagement.Domain.Repositories;

namespace CustomerManagement.Application.UseCases.GetAllCustomers;

public class GetAllCustomersHandler
{
    private readonly ICustomerRepository _customerRepository;

    public GetAllCustomersHandler(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task<Result<IEnumerable<CustomerDto>>> HandleAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var customers = await _customerRepository.GetAllAsync(cancellationToken);
            var customerDtos = customers.Select(c => c.ToDto());

            return Result<IEnumerable<CustomerDto>>.Success(customerDtos);
        }
        catch (Exception ex)
        {
            return Result<IEnumerable<CustomerDto>>.Failure($"An error occurred while retrieving customers: {ex.Message}");
        }
    }
}
```

#### 7.4 Update Customer Use Case
**File**: `src/CustomerManagement.Application/UseCases/UpdateCustomer/UpdateCustomerHandler.cs`
```csharp
using CustomerManagement.Application.Common;
using CustomerManagement.Application.DTOs;
using CustomerManagement.Application.Mappings;
using CustomerManagement.Domain.Repositories;

namespace CustomerManagement.Application.UseCases.UpdateCustomer;

public class UpdateCustomerHandler
{
    private readonly ICustomerRepository _customerRepository;

    public UpdateCustomerHandler(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task<Result<CustomerDto>> HandleAsync(
        string id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var customer = await _customerRepository.GetByIdAsync(id, cancellationToken);

            if (customer == null)
            {
                return Result<CustomerDto>.Failure($"Customer with ID '{id}' not found");
            }

            // Create value objects
            var email = request.Email.ToEmail();
            var phoneNumber = request.PhoneNumber.ToPhoneNumber();
            var address = request.Address.ToAddress();

            // Update customer using domain method
            customer.Update(
                request.FirstName,
                request.LastName,
                email,
                phoneNumber,
                address
            );

            await _customerRepository.UpdateAsync(customer, cancellationToken);

            return Result<CustomerDto>.Success(customer.ToDto());
        }
        catch (ArgumentException ex)
        {
            return Result<CustomerDto>.Failure(ex.Message);
        }
        catch (Exception ex)
        {
            return Result<CustomerDto>.Failure($"An error occurred while updating customer: {ex.Message}");
        }
    }
}
```

#### 7.5 Delete Customer Use Case
**File**: `src/CustomerManagement.Application/UseCases/DeleteCustomer/DeleteCustomerHandler.cs`
```csharp
using CustomerManagement.Application.Common;
using CustomerManagement.Domain.Repositories;

namespace CustomerManagement.Application.UseCases.DeleteCustomer;

public class DeleteCustomerHandler
{
    private readonly ICustomerRepository _customerRepository;

    public DeleteCustomerHandler(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task<Result> HandleAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var exists = await _customerRepository.ExistsAsync(id, cancellationToken);

            if (!exists)
            {
                return Result.Failure($"Customer with ID '{id}' not found");
            }

            await _customerRepository.DeleteAsync(id, cancellationToken);

            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure($"An error occurred while deleting customer: {ex.Message}");
        }
    }
}
```

### Step 8: Implement Customer Service

**File**: `src/CustomerManagement.Application/Services/CustomerService.cs`
```csharp
using CustomerManagement.Application.Common;
using CustomerManagement.Application.DTOs;
using CustomerManagement.Application.Interfaces;
using CustomerManagement.Application.UseCases.CreateCustomer;
using CustomerManagement.Application.UseCases.DeleteCustomer;
using CustomerManagement.Application.UseCases.GetAllCustomers;
using CustomerManagement.Application.UseCases.GetCustomer;
using CustomerManagement.Application.UseCases.UpdateCustomer;
using CustomerManagement.Domain.Repositories;

namespace CustomerManagement.Application.Services;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IMessagePublisher _messagePublisher;

    public CustomerService(
        ICustomerRepository customerRepository,
        IMessagePublisher messagePublisher)
    {
        _customerRepository = customerRepository;
        _messagePublisher = messagePublisher;
    }

    public async Task<Result<CustomerDto>> CreateAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        var handler = new CreateCustomerHandler(_customerRepository, _messagePublisher);
        return await handler.HandleAsync(request, cancellationToken);
    }

    public async Task<Result<CustomerDto>> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var handler = new GetCustomerByIdHandler(_customerRepository);
        return await handler.HandleAsync(id, cancellationToken);
    }

    public async Task<Result<IEnumerable<CustomerDto>>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var handler = new GetAllCustomersHandler(_customerRepository);
        return await handler.HandleAsync(cancellationToken);
    }

    public async Task<Result<CustomerDto>> UpdateAsync(
        string id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        var handler = new UpdateCustomerHandler(_customerRepository);
        return await handler.HandleAsync(id, request, cancellationToken);
    }

    public async Task<Result> DeleteAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var handler = new DeleteCustomerHandler(_customerRepository);
        return await handler.HandleAsync(id, cancellationToken);
    }
}
```

Create the Services folder:
```bash
mkdir -p src/CustomerManagement.Application/Services
```

## Technical Requirements

1. **Target Framework**: .NET 8.0
2. **Dependencies**: Only reference Domain project
3. **No Infrastructure**: No database or messaging libraries
4. **Pattern**: Use Case handlers for each operation
5. **Error Handling**: Use Result pattern instead of exceptions

## Acceptance Criteria

- [ ] Application project builds successfully
- [ ] Only depends on Domain project (check .csproj)
- [ ] All DTOs implemented:
  - CustomerDto
  - CreateCustomerRequest
  - UpdateCustomerRequest
  - AddressDto
- [ ] Result pattern implemented for success/failure handling
- [ ] All 5 use case handlers implemented:
  - CreateCustomerHandler
  - GetCustomerByIdHandler
  - GetAllCustomersHandler
  - UpdateCustomerHandler
  - DeleteCustomerHandler
- [ ] ICustomerService interface defined
- [ ] CustomerService implementation using handlers
- [ ] IMessagePublisher interface defined
- [ ] Mapping extensions implemented for Customer → DTO conversion
- [ ] No business logic in application layer (delegated to domain)
- [ ] All handlers use repository and domain entities correctly
- [ ] CreateCustomer publishes domain events via IMessagePublisher

## Testing Instructions

```bash
# Build the application project
dotnet build src/CustomerManagement.Application/CustomerManagement.Application.csproj

# Verify only Domain dependency
cat src/CustomerManagement.Application/CustomerManagement.Application.csproj | grep ProjectReference

# Should only show reference to Domain project
```

## Handoff

**What the next agents need from this task:**
- **Agent 3 (MongoDB)**: Will use repository interface to implement persistence
- **Agent 4 (Kafka)**: Will implement IMessagePublisher interface
- **Agent 5 (API)**: Will use ICustomerService and DTOs for endpoints

**Key Files for Reference:**
- `src/CustomerManagement.Application/Interfaces/ICustomerService.cs` - Service contract
- `src/CustomerManagement.Application/Interfaces/IMessagePublisher.cs` - Messaging contract
- `src/CustomerManagement.Application/DTOs/*.cs` - Request/Response models
- `src/CustomerManagement.Application/Services/CustomerService.cs` - Service implementation

## Notes

- Application layer orchestrates but doesn't contain business rules
- Use Result pattern for clean error handling
- Handlers are single-purpose and testable
- DTOs prevent domain entities from leaking to API layer
- Domain events published through abstraction (IMessagePublisher)
