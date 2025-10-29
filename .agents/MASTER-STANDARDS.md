# Master Standards: Clean Architecture & Domain-Driven Design for .NET

## Document Purpose

This document establishes the **mandatory standards** for implementing the Customer Management API. All agents and developers must adhere to these principles to ensure architectural integrity, maintainability, and code quality.

**Status**: MANDATORY - All code must comply with these standards.

---

## Table of Contents

1. [Clean Architecture Principles](#clean-architecture-principles)
2. [Domain-Driven Design (DDD) Principles](#domain-driven-design-principles)
3. [.NET Coding Standards](#net-coding-standards)
4. [Layer-Specific Rules](#layer-specific-rules)
5. [Design Patterns](#design-patterns)
6. [Security Standards](#security-standards)
7. [Testing Standards](#testing-standards)
8. [Documentation Standards](#documentation-standards)

---

## Clean Architecture Principles

### The Dependency Rule

**GOLDEN RULE**: Dependencies must point INWARD only. Inner layers must never depend on outer layers.

```
┌─────────────────────────────────────────┐
│         Presentation (API)              │  ← Outermost Layer
│  ┌───────────────────────────────────┐  │
│  │     Infrastructure Layer          │  │
│  │  ┌─────────────────────────────┐  │  │
│  │  │   Application Layer         │  │  │
│  │  │  ┌───────────────────────┐  │  │  │
│  │  │  │    Domain Layer       │  │  │  │  ← Innermost Layer
│  │  │  │  (Pure Business)      │  │  │  │     (Zero Dependencies)
│  │  │  └───────────────────────┘  │  │  │
│  │  └─────────────────────────────┘  │  │
│  └───────────────────────────────────┘  │
└─────────────────────────────────────────┘

Dependency Direction: Outer → Inner ONLY
```

### Layer Responsibilities

#### 1. Domain Layer (Core)
**Purpose**: Business logic and rules
**Dependencies**: NONE - Must be completely independent
**Contains**:
- Entities (aggregate roots)
- Value Objects
- Domain Events
- Specifications
- Repository Interfaces (contracts only)
- Domain Exceptions

**MUST NOT contain**:
- Database access code
- HTTP/API concerns
- External library dependencies
- Infrastructure code
- UI logic

**Example Violations** ❌:
```csharp
// WRONG - Domain depending on Infrastructure
using MongoDB.Bson;
using System.ComponentModel.DataAnnotations; // EF Core attribute
```

**Correct Approach** ✅:
```csharp
// RIGHT - Pure domain logic
namespace CustomerManagement.Domain.Entities;

public class Customer : Entity
{
    public Email Email { get; private set; }

    public static Customer Create(string firstName, string lastName, Email email)
    {
        // Pure business logic
    }
}
```

#### 2. Application Layer (Use Cases)
**Purpose**: Orchestrate domain logic and coordinate workflows
**Dependencies**: Domain layer ONLY
**Contains**:
- Use Case Handlers
- DTOs (Data Transfer Objects)
- Service Interfaces
- Application Services
- Mapping Extensions
- Result Pattern implementations

**MUST NOT contain**:
- Database implementation details
- HTTP/REST concerns
- Framework-specific code (except DI abstractions)

**Example Violations** ❌:
```csharp
// WRONG - Application depending on Infrastructure
using MongoDB.Driver;
using Confluent.Kafka;
```

**Correct Approach** ✅:
```csharp
// RIGHT - Depends only on abstractions
using CustomerManagement.Domain.Repositories;

public class CreateCustomerHandler
{
    private readonly ICustomerRepository _repository; // Interface from Domain
    private readonly IMessagePublisher _publisher;    // Interface from Application
}
```

#### 3. Infrastructure Layer (External Concerns)
**Purpose**: Implement interfaces defined by inner layers
**Dependencies**: Application + Domain layers
**Contains**:
- Repository implementations
- Database contexts
- Message publishers
- External service clients
- File system access
- Email/SMS services

**MUST**:
- Implement interfaces from Domain/Application
- Use Dependency Injection
- Handle infrastructure failures gracefully

**Correct Approach** ✅:
```csharp
// RIGHT - Implements interface from Domain
using CustomerManagement.Domain.Repositories;
using MongoDB.Driver;

public class CustomerRepository : ICustomerRepository
{
    private readonly IMongoCollection<CustomerDocument> _collection;

    public async Task<Customer?> GetByIdAsync(string id)
    {
        var document = await _collection.Find(x => x.Id == id).FirstOrDefaultAsync();
        return document != null ? CustomerMapper.ToDomain(document) : null;
    }
}
```

#### 4. Presentation Layer (API)
**Purpose**: Expose application functionality via HTTP endpoints
**Dependencies**: Application + Infrastructure layers
**Contains**:
- Minimal API endpoints
- Controllers (if using MVC)
- Middleware
- Swagger configuration
- Request/Response models (if different from DTOs)

**MUST NOT**:
- Reference Domain entities directly in responses
- Contain business logic
- Bypass Application layer services

**Example Violations** ❌:
```csharp
// WRONG - API using domain entities directly
app.MapPost("/customers", (Customer customer) => { }); // Domain entity exposed
```

**Correct Approach** ✅:
```csharp
// RIGHT - API uses DTOs
app.MapPost("/customers", async (CreateCustomerRequest request, ICustomerService service) =>
{
    var result = await service.CreateCustomerAsync(request);
    return result.IsSuccess ? Results.Created($"/customers/{result.Value.Id}", result.Value)
                            : Results.BadRequest(result.Error);
});
```

---

## Domain-Driven Design Principles

### Ubiquitous Language

**Rule**: Use the same terminology in code, documentation, and conversations with domain experts.

**Examples**:
- ✅ `Customer.Activate()` not `Customer.SetActiveTrue()`
- ✅ `Email` value object not `string email`
- ✅ `CustomerCreatedEvent` not `CustomerAddedEvent`

### Building Blocks

#### 1. Entities
**Definition**: Objects with identity that persists over time

**Requirements**:
- Must have unique identifier (Id)
- Identity equality (two entities with same Id are equal)
- Mutable state (but controlled through methods)
- Lifecycle tracking (CreatedAt, UpdatedAt)

**Template**:
```csharp
public abstract class Entity
{
    public string Id { get; protected set; } = Guid.NewGuid().ToString();
    public DateTime CreatedAt { get; protected set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; protected set; }

    protected void MarkAsModified()
    {
        UpdatedAt = DateTime.UtcNow;
    }

    public override bool Equals(object? obj)
    {
        if (obj is not Entity other) return false;
        return Id == other.Id;
    }

    public override int GetHashCode() => Id.GetHashCode();
}
```

#### 2. Value Objects
**Definition**: Objects defined by their attributes, not identity

**Requirements**:
- Immutable (no setters after construction)
- Value equality (two value objects with same values are equal)
- Self-validating (validation in factory method)
- No identity

**Template**:
```csharp
public class Email
{
    public string Value { get; private set; }

    private Email(string value) // Private constructor
    {
        Value = value;
    }

    public static Email Create(string email) // Factory method with validation
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email cannot be empty");

        if (!IsValidEmail(email))
            throw new ArgumentException("Invalid email format");

        return new Email(email.ToLowerInvariant());
    }

    // Value equality
    public override bool Equals(object? obj) =>
        obj is Email other && Value == other.Value;

    public override int GetHashCode() => Value.GetHashCode();

    public override string ToString() => Value;
}
```

**Usage**:
```csharp
// ✅ Correct
var email = Email.Create("user@example.com");

// ❌ Wrong
var email = new Email { Value = "user@example.com" }; // Can't do this - private constructor
```

#### 3. Aggregate Roots
**Definition**: Cluster of entities and value objects with a root entity

**Requirements**:
- Single entry point for all operations
- Enforce invariants across the aggregate
- Control access to child entities
- Raise domain events for state changes

**Template**:
```csharp
public class Customer : Entity // Aggregate Root
{
    // Private setters - controlled mutation
    public string FirstName { get; private set; }
    public Email Email { get; private set; }
    public Address? Address { get; private set; } // Child value object

    private readonly List<DomainEvent> _domainEvents = new();
    public IReadOnlyCollection<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for persistence
    private Customer() { }

    // Factory method enforces business rules
    public static Customer Create(string firstName, string lastName, Email email)
    {
        // Validate invariants
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name required");

        var customer = new Customer
        {
            FirstName = firstName,
            Email = email
        };

        // Raise domain event
        customer.AddDomainEvent(new CustomerCreatedEvent(customer.Id));

        return customer;
    }

    // Behavior methods (not property setters)
    public void UpdateEmail(Email newEmail)
    {
        if (Email.Equals(newEmail)) return;

        Email = newEmail;
        MarkAsModified();
        AddDomainEvent(new CustomerEmailChangedEvent(Id, newEmail.Value));
    }

    private void AddDomainEvent(DomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
```

#### 4. Domain Events
**Definition**: Something that happened in the domain that domain experts care about

**Requirements**:
- Immutable (read-only properties)
- Past tense naming (CustomerCreatedEvent, not CreateCustomerEvent)
- Timestamp of occurrence
- Unique event ID

**Template**:
```csharp
public abstract class DomainEvent
{
    public string EventId { get; } = Guid.NewGuid().ToString();
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
}

public class CustomerCreatedEvent : DomainEvent
{
    public string CustomerId { get; }
    public string Email { get; }

    public CustomerCreatedEvent(string customerId, string email)
    {
        CustomerId = customerId;
        Email = email;
    }
}
```

#### 5. Repositories
**Definition**: Abstraction for aggregate persistence

**Requirements**:
- One repository per aggregate root
- Interface in Domain layer, implementation in Infrastructure
- Collection-like interface (Add, Remove, Get)
- Return domain entities, not data models

**Template**:
```csharp
// Domain Layer - Interface
public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Customer>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Customer customer, CancellationToken cancellationToken = default);
    Task UpdateAsync(Customer customer, CancellationToken cancellationToken = default);
    Task DeleteAsync(string id, CancellationToken cancellationToken = default);
}

// Infrastructure Layer - Implementation
public class CustomerRepository : ICustomerRepository
{
    private readonly IMongoCollection<CustomerDocument> _collection;

    public async Task<Customer?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var document = await _collection.Find(x => x.Id == id)
            .FirstOrDefaultAsync(cancellationToken);
        return document != null ? CustomerMapper.ToDomain(document) : null;
    }
}
```

#### 6. Specifications
**Definition**: Encapsulate business rules as composable objects

**Template**:
```csharp
public interface ISpecification<T>
{
    bool IsSatisfiedBy(T entity);
    string GetErrorMessage();
}

public abstract class CompositeSpecification<T> : ISpecification<T>
{
    public abstract bool IsSatisfiedBy(T entity);
    public abstract string GetErrorMessage();

    public ISpecification<T> And(ISpecification<T> other) =>
        new AndSpecification<T>(this, other);

    public ISpecification<T> Or(ISpecification<T> other) =>
        new OrSpecification<T>(this, other);
}

// Usage
var validNameSpec = new CustomerMustHaveValidNameSpecification();
var activeSpec = new CustomerMustBeActiveSpecification();
var compositeSpec = validNameSpec.And(activeSpec);

if (!compositeSpec.IsSatisfiedBy(customer))
{
    throw new DomainException(compositeSpec.GetErrorMessage());
}
```

---

## .NET Coding Standards

### General Principles

1. **SOLID Principles**
   - **S**ingle Responsibility: One class, one reason to change
   - **O**pen/Closed: Open for extension, closed for modification
   - **L**iskov Substitution: Derived classes must be substitutable
   - **I**nterface Segregation: Many specific interfaces > one general
   - **D**ependency Inversion: Depend on abstractions, not concretions

2. **DRY (Don't Repeat Yourself)**
   - Extract common logic to reusable methods
   - Use inheritance and composition appropriately

3. **YAGNI (You Aren't Gonna Need It)**
   - Don't add functionality until necessary
   - Avoid over-engineering

### Naming Conventions

```csharp
// Namespaces: PascalCase
namespace CustomerManagement.Domain.Entities;

// Classes: PascalCase
public class CustomerService { }

// Interfaces: PascalCase with 'I' prefix
public interface ICustomerRepository { }

// Methods: PascalCase
public async Task<Customer?> GetByIdAsync(string id) { }

// Private fields: _camelCase with underscore
private readonly ICustomerRepository _repository;

// Properties: PascalCase
public string FirstName { get; private set; }

// Parameters: camelCase
public void UpdateEmail(string emailAddress) { }

// Local variables: camelCase
var customer = await _repository.GetByIdAsync(id);

// Constants: PascalCase
public const int MaxNameLength = 100;

// Async methods: Suffix with 'Async'
public async Task<Result> CreateCustomerAsync(CreateCustomerRequest request) { }
```

### File Organization

```csharp
// 1. Using statements (system first, then third-party, then project)
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using MongoDB.Driver;

using CustomerManagement.Domain.Entities;
using CustomerManagement.Domain.ValueObjects;

// 2. Namespace
namespace CustomerManagement.Infrastructure.Repositories;

// 3. Class (one class per file, file name matches class name)
public class CustomerRepository : ICustomerRepository
{
    // 4. Private fields
    private readonly IMongoCollection<CustomerDocument> _collection;
    private readonly ILogger<CustomerRepository> _logger;

    // 5. Constructor
    public CustomerRepository(
        IMongoCollection<CustomerDocument> collection,
        ILogger<CustomerRepository> logger)
    {
        _collection = collection;
        _logger = logger;
    }

    // 6. Public methods
    public async Task<Customer?> GetByIdAsync(string id)
    {
        // Implementation
    }

    // 7. Private methods
    private CustomerDocument MapToDocument(Customer customer)
    {
        // Implementation
    }
}
```

### C# Language Features

#### Nullable Reference Types (REQUIRED)
```csharp
// Enable in .csproj
<Nullable>enable</Nullable>

// Use ? for nullable references
public class Customer
{
    public string FirstName { get; set; }      // Required (non-nullable)
    public string? MiddleName { get; set; }    // Optional (nullable)
    public Address? Address { get; set; }      // Optional value object
}

// Use null-forgiving operator sparingly
var customer = customers.FirstOrDefault()!; // Only if you're certain
```

#### Record Types (for DTOs and Value Objects)
```csharp
// DTOs as records (immutable by default)
public record CreateCustomerRequest(
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    AddressDto? Address
);

// Value objects can also be records
public record Email
{
    public string Value { get; init; }

    private Email(string value) => Value = value;

    public static Email Create(string email)
    {
        // Validation
        return new Email(email.ToLowerInvariant());
    }
}
```

#### Pattern Matching
```csharp
// Use pattern matching for cleaner code
public string GetCustomerStatus(Customer customer) => customer switch
{
    { IsActive: true, Email: not null } => "Active with email",
    { IsActive: true } => "Active without email",
    { IsActive: false } => "Inactive",
    _ => "Unknown"
};
```

#### Async/Await (MANDATORY for I/O)
```csharp
// ✅ Correct - Async all the way
public async Task<Result<CustomerDto>> CreateCustomerAsync(
    CreateCustomerRequest request,
    CancellationToken cancellationToken = default)
{
    var customer = Customer.Create(request.FirstName, request.LastName, email);
    await _repository.AddAsync(customer, cancellationToken);
    await _messagePublisher.PublishAsync(customer.DomainEvents, cancellationToken);
    return Result<CustomerDto>.Success(customer.ToDto());
}

// ❌ Wrong - Blocking async code
public Result<CustomerDto> CreateCustomer(CreateCustomerRequest request)
{
    var customer = Customer.Create(request.FirstName, request.LastName, email);
    _repository.AddAsync(customer).Wait(); // Don't do this!
    return Result<CustomerDto>.Success(customer.ToDto());
}
```

#### Dependency Injection (REQUIRED)
```csharp
// Register services in Program.cs or extension methods
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDomainServices(this IServiceCollection services)
    {
        // Register with appropriate lifetime
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddSingleton<IMessagePublisher, KafkaProducer>();
        services.AddTransient<CreateCustomerHandler>();

        return services;
    }
}

// Use constructor injection
public class CustomerService
{
    private readonly ICustomerRepository _repository;
    private readonly IMessagePublisher _publisher;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(
        ICustomerRepository repository,
        IMessagePublisher publisher,
        ILogger<CustomerService> logger)
    {
        _repository = repository;
        _publisher = publisher;
        _logger = logger;
    }
}
```

---

## Layer-Specific Rules

### Domain Layer Requirements

**MUST**:
- ✅ Have ZERO external dependencies (no NuGet packages except testing)
- ✅ Use factory methods for entity creation
- ✅ Use private setters on properties
- ✅ Validate invariants in constructors/methods
- ✅ Emit domain events for state changes
- ✅ Implement value objects for primitive obsession
- ✅ Define repository interfaces (not implementations)

**MUST NOT**:
- ❌ Reference any infrastructure libraries
- ❌ Have public property setters
- ❌ Use data annotations (like [Required], [MaxLength])
- ❌ Implement repository interfaces (only define them)
- ❌ Contain persistence logic

**Verification**:
```bash
# Check Domain project has no dependencies
cat src/CustomerManagement.Domain/*.csproj | grep PackageReference
# Should return nothing
```

### Application Layer Requirements

**MUST**:
- ✅ Define service interfaces
- ✅ Use DTOs for data transfer (never expose domain entities)
- ✅ Implement use case handlers (one per use case)
- ✅ Use Result pattern for error handling
- ✅ Coordinate infrastructure through interfaces
- ✅ Map between DTOs and domain entities

**MUST NOT**:
- ❌ Reference infrastructure implementations
- ❌ Contain infrastructure concerns (DB, messaging, etc.)
- ❌ Use domain entities as DTOs
- ❌ Throw exceptions for business rule violations (use Result pattern)

**Example**:
```csharp
// ✅ Correct - Application service
public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _repository;
    private readonly IMessagePublisher _publisher;

    public async Task<Result<CustomerDto>> CreateCustomerAsync(CreateCustomerRequest request)
    {
        // Validate uniqueness
        var existing = await _repository.GetByEmailAsync(request.Email);
        if (existing != null)
            return Result<CustomerDto>.Failure("Email already exists");

        // Create domain entity
        var email = Email.Create(request.Email);
        var customer = Customer.Create(request.FirstName, request.LastName, email);

        // Persist
        await _repository.AddAsync(customer);

        // Publish events
        await _publisher.PublishAsync(customer.DomainEvents);
        customer.ClearDomainEvents();

        // Return DTO
        return Result<CustomerDto>.Success(customer.ToDto());
    }
}
```

### Infrastructure Layer Requirements

**MUST**:
- ✅ Implement interfaces from Domain/Application layers
- ✅ Use proper ORM/database libraries
- ✅ Handle infrastructure exceptions gracefully
- ✅ Map between domain entities and data models
- ✅ Register services in DI container
- ✅ Implement health checks for external dependencies

**MUST NOT**:
- ❌ Expose infrastructure details to outer layers
- ❌ Return data models directly (always map to domain entities)
- ❌ Catch and swallow exceptions without logging

**Example**:
```csharp
// ✅ Correct - Infrastructure implementation
public class CustomerRepository : ICustomerRepository
{
    private readonly IMongoCollection<CustomerDocument> _collection;
    private readonly ILogger<CustomerRepository> _logger;

    public async Task<Customer?> GetByIdAsync(string id, CancellationToken cancellationToken)
    {
        try
        {
            var document = await _collection
                .Find(x => x.Id == id)
                .FirstOrDefaultAsync(cancellationToken);

            return document != null ? CustomerMapper.ToDomain(document) : null;
        }
        catch (MongoException ex)
        {
            _logger.LogError(ex, "Error retrieving customer {CustomerId}", id);
            throw; // Re-throw, don't swallow
        }
    }
}
```

### Presentation Layer (API) Requirements

**MUST**:
- ✅ Use DTOs, never domain entities
- ✅ Validate input (model validation)
- ✅ Return appropriate HTTP status codes
- ✅ Use middleware for cross-cutting concerns
- ✅ Document APIs with Swagger/OpenAPI
- ✅ Handle exceptions globally (middleware)

**MUST NOT**:
- ❌ Contain business logic
- ❌ Reference domain entities in request/response
- ❌ Bypass application layer services
- ❌ Implement data access directly

**Example**:
```csharp
// ✅ Correct - Minimal API endpoint
public static class CustomerEndpoints
{
    public static void MapCustomerEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/customers", async (
            CreateCustomerRequest request,
            ICustomerService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.CreateCustomerAsync(request, cancellationToken);

            return result.IsSuccess
                ? Results.Created($"/api/customers/{result.Value.Id}", result.Value)
                : Results.BadRequest(new { error = result.Error });
        })
        .WithName("CreateCustomer")
        .WithOpenApi(operation => new(operation)
        {
            Summary = "Create a new customer",
            Description = "Creates a new customer and publishes creation event"
        })
        .Produces<CustomerDto>(StatusCodes.Status201Created)
        .Produces<ErrorResponse>(StatusCodes.Status400BadRequest);
    }
}
```

---

## Design Patterns

### 1. Result Pattern (REQUIRED for Application Layer)

**Purpose**: Functional error handling without exceptions

```csharp
public class Result<T>
{
    public bool IsSuccess { get; }
    public T Value { get; }
    public string Error { get; }

    private Result(bool isSuccess, T value, string error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    public static Result<T> Success(T value) =>
        new Result<T>(true, value, string.Empty);

    public static Result<T> Failure(string error) =>
        new Result<T>(false, default!, error);
}

// Non-generic version
public class Result
{
    public bool IsSuccess { get; }
    public string Error { get; }

    public static Result Success() =>
        new Result(true, string.Empty);

    public static Result Failure(string error) =>
        new Result(false, error);
}
```

### 2. Repository Pattern (REQUIRED)

**Interface in Domain, Implementation in Infrastructure**

```csharp
// Domain Layer
public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task AddAsync(Customer customer, CancellationToken cancellationToken = default);
    Task UpdateAsync(Customer customer, CancellationToken cancellationToken = default);
}

// Infrastructure Layer
public class CustomerRepository : ICustomerRepository
{
    // MongoDB implementation
}
```

### 3. Factory Pattern (REQUIRED for Domain Entities)

```csharp
public class Customer : Entity
{
    // Private constructor
    private Customer(string firstName, string lastName, Email email)
    {
        FirstName = firstName;
        LastName = lastName;
        Email = email;
    }

    // Factory method
    public static Customer Create(string firstName, string lastName, Email email)
    {
        // Validation
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name required", nameof(firstName));

        // Construction
        var customer = new Customer(firstName, lastName, email);

        // Domain event
        customer.AddDomainEvent(new CustomerCreatedEvent(customer.Id));

        return customer;
    }
}
```

### 4. Specification Pattern (RECOMMENDED)

**See Domain-Driven Design section above**

### 5. Mapper Pattern

```csharp
public static class CustomerMapper
{
    // Domain Entity → DTO
    public static CustomerDto ToDto(this Customer customer) => new(
        customer.Id,
        customer.FirstName,
        customer.LastName,
        customer.Email.Value,
        customer.PhoneNumber?.Value,
        customer.Address?.ToDto(),
        customer.IsActive,
        customer.CreatedAt
    );

    // Document → Domain Entity
    public static Customer ToDomain(CustomerDocument document)
    {
        var email = Email.Create(document.Email);
        var customer = Customer.Create(
            document.FirstName,
            document.LastName,
            email
        );

        // Restore state (reflection or private setters)
        typeof(Customer).GetProperty(nameof(Customer.Id))!
            .SetValue(customer, document.Id);

        return customer;
    }
}
```

---

## Security Standards

### 1. Input Validation (MANDATORY)

```csharp
// Validate in Domain (value objects)
public static Email Create(string email)
{
    if (string.IsNullOrWhiteSpace(email))
        throw new ArgumentException("Email required");

    if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        throw new ArgumentException("Invalid email format");

    return new Email(email.ToLowerInvariant());
}

// Validate in API (middleware or filters)
public class ValidationFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<CreateCustomerRequest>().FirstOrDefault();
        if (request == null)
            return Results.BadRequest("Invalid request");

        // Additional validation
        return await next(context);
    }
}
```

### 2. Secrets Management

**MUST NOT**:
- ❌ Store secrets in appsettings.json (commit to git)
- ❌ Hardcode connection strings
- ❌ Commit API keys or passwords

**MUST**:
- ✅ Use environment variables for Docker
- ✅ Use Azure Key Vault / AWS Secrets Manager for production
- ✅ Use User Secrets for local development

```csharp
// Development: dotnet user-secrets set "MongoDbSettings:ConnectionString" "mongodb://..."

// Docker: Environment variables in docker-compose.yml
environment:
  - MongoDbSettings__ConnectionString=mongodb://mongodb:27017

// Code: Read from configuration
var connectionString = configuration["MongoDbSettings:ConnectionString"];
```

### 3. SQL/NoSQL Injection Prevention

```csharp
// ✅ Correct - Parameterized queries
var filter = Builders<CustomerDocument>.Filter.Eq(x => x.Email, email);
var customer = await _collection.Find(filter).FirstOrDefaultAsync();

// ❌ Wrong - String concatenation
var query = $"SELECT * FROM Customers WHERE Email = '{email}'"; // Don't do this
```

### 4. CORS Configuration

```csharp
// ❌ Wrong - Too permissive
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin() // Don't use in production!
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// ✅ Correct - Specific origins
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("https://yourdomain.com", "https://app.yourdomain.com")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});
```

---

## Testing Standards

### Unit Testing (Domain Layer)

```csharp
public class CustomerTests
{
    [Fact]
    public void Create_WithValidData_ShouldCreateCustomer()
    {
        // Arrange
        var email = Email.Create("test@example.com");

        // Act
        var customer = Customer.Create("John", "Doe", email);

        // Assert
        Assert.NotNull(customer);
        Assert.Equal("John", customer.FirstName);
        Assert.True(customer.IsActive);
        Assert.Single(customer.DomainEvents);
        Assert.IsType<CustomerCreatedEvent>(customer.DomainEvents.First());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithInvalidFirstName_ShouldThrowException(string firstName)
    {
        // Arrange
        var email = Email.Create("test@example.com");

        // Act & Assert
        Assert.Throws<ArgumentException>(() =>
            Customer.Create(firstName, "Doe", email));
    }
}
```

### Integration Testing

```csharp
public class CustomerRepositoryIntegrationTests : IClassFixture<MongoDbFixture>
{
    private readonly ICustomerRepository _repository;

    [Fact]
    public async Task AddAsync_ShouldPersistCustomer()
    {
        // Arrange
        var customer = Customer.Create("John", "Doe", Email.Create("test@example.com"));

        // Act
        await _repository.AddAsync(customer);
        var retrieved = await _repository.GetByIdAsync(customer.Id);

        // Assert
        Assert.NotNull(retrieved);
        Assert.Equal(customer.Id, retrieved.Id);
        Assert.Equal("John", retrieved.FirstName);
    }
}
```

---

## Documentation Standards

### XML Documentation Comments

```csharp
/// <summary>
/// Represents a customer in the system.
/// </summary>
public class Customer : Entity
{
    /// <summary>
    /// Creates a new customer with the specified details.
    /// </summary>
    /// <param name="firstName">The customer's first name. Cannot be null or empty.</param>
    /// <param name="lastName">The customer's last name. Cannot be null or empty.</param>
    /// <param name="email">The customer's email address. Must be valid.</param>
    /// <returns>A new customer instance.</returns>
    /// <exception cref="ArgumentException">Thrown when firstName or lastName is invalid.</exception>
    public static Customer Create(string firstName, string lastName, Email email)
    {
        // Implementation
    }
}
```

### Code Comments

```csharp
// ✅ Good comments explain WHY
// We use lowercase for email comparison to ensure case-insensitive matching
return new Email(email.ToLowerInvariant());

// ❌ Bad comments explain WHAT (code already shows this)
// Convert email to lowercase
return new Email(email.ToLowerInvariant());
```

---

## Enforcement Checklist

Before committing code, verify:

### Domain Layer
- [ ] Zero external dependencies (check .csproj)
- [ ] All entities have private constructors + factory methods
- [ ] All properties have private setters
- [ ] Value objects are immutable
- [ ] Domain events emitted for state changes
- [ ] No infrastructure references

### Application Layer
- [ ] Uses DTOs (not domain entities) for data transfer
- [ ] Result pattern used for error handling
- [ ] No infrastructure implementations referenced
- [ ] CancellationTokens passed through async calls
- [ ] Mapping between domain entities and DTOs

### Infrastructure Layer
- [ ] Implements interfaces from Domain/Application
- [ ] Maps data models to domain entities
- [ ] Health checks implemented
- [ ] Proper exception handling and logging
- [ ] Services registered in DI container

### API Layer
- [ ] Uses DTOs (never domain entities)
- [ ] Proper HTTP status codes returned
- [ ] OpenAPI documentation complete
- [ ] Global exception handling middleware
- [ ] CORS configured appropriately

### General
- [ ] Async/await used for all I/O operations
- [ ] CancellationTokens accepted and passed
- [ ] Nullable reference types enabled
- [ ] No compiler warnings
- [ ] SOLID principles followed
- [ ] Security best practices applied
- [ ] Unit tests written for business logic

---

## Conclusion

These standards are **non-negotiable**. They ensure:
- ✅ Maintainable, testable code
- ✅ Proper separation of concerns
- ✅ Domain-centric design
- ✅ Flexibility to change infrastructure
- ✅ Security and reliability
- ✅ Consistency across the codebase

All agents must reference this document and ensure compliance. Quality Control (Agent 7) will verify adherence to these standards.

**When in doubt**: Favor domain purity, explicit dependencies, and simple solutions over clever code.
