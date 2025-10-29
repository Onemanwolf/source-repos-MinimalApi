# Agent 3: Infrastructure Layer - MongoDB Repository

## ⚠️ MANDATORY: Read Standards First

**Before starting this agent, you MUST read and understand:**
📋 **[MASTER-STANDARDS.md](./MASTER-STANDARDS.md)** - Clean Architecture, DDD, and .NET coding standards

This document defines the mandatory standards for:
- Clean Architecture principles and dependency rules
- Infrastructure Layer requirements (Repository implementation, Mapping)
- .NET coding standards and async/await patterns
- Repository Pattern implementation
- Security standards (connection strings, input validation)

**All code must comply with these standards.** Violations will be caught in Agent 7 (Quality Control).

---

## Objective
Implement MongoDB persistence infrastructure including repository implementation, database context configuration, and entity mappings. This provides the concrete implementation of the ICustomerRepository interface.

## Context
The Infrastructure layer contains implementations of interfaces defined in the Domain layer. For MongoDB:
- **Repository Pattern**: Concrete implementation of ICustomerRepository
- **Data Mapping**: Convert between domain entities and MongoDB documents
- **Connection Management**: MongoDB client and database configuration
- **Clean Architecture**: Infrastructure depends on Domain, not vice versa

## Dependencies
**Requires Agent 1 Complete**: Needs ICustomerRepository interface and Customer entity from Domain layer.

## Detailed Tasks

### Step 1: Create Infrastructure Project
```bash
# Create Infrastructure project (Class Library)
dotnet new classlib -n CustomerManagement.Infrastructure -o src/CustomerManagement.Infrastructure
dotnet sln add src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj

# Add reference to Domain project
dotnet add src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj reference src/CustomerManagement.Domain/CustomerManagement.Domain.csproj

# Remove default Class1.cs
rm src/CustomerManagement.Infrastructure/Class1.cs
```

### Step 2: Add MongoDB NuGet Package
```bash
# Add MongoDB Driver
dotnet add src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj package MongoDB.Driver
```

### Step 3: Create Infrastructure Folder Structure
Create the following folder structure inside `src/CustomerManagement.Infrastructure/`:
```
CustomerManagement.Infrastructure/
├── Persistence/
│   ├── MongoDB/
│   │   ├── Configurations/
│   │   ├── Repositories/
│   │   └── Context/
└── Messaging/
    └── Kafka/
```

### Step 4: Implement MongoDB Configuration

#### 4.1 MongoDB Settings Class
**File**: `src/CustomerManagement.Infrastructure/Persistence/MongoDB/MongoDbSettings.cs`
```csharp
namespace CustomerManagement.Infrastructure.Persistence.MongoDB;

public class MongoDbSettings
{
    public string ConnectionString { get; set; } = "mongodb://localhost:27017";
    public string DatabaseName { get; set; } = "CustomerManagementDb";
    public string CustomersCollectionName { get; set; } = "Customers";
}
```

#### 4.2 MongoDB Context
**File**: `src/CustomerManagement.Infrastructure/Persistence/MongoDB/Context/MongoDbContext.cs`
```csharp
using MongoDB.Driver;

namespace CustomerManagement.Infrastructure.Persistence.MongoDB.Context;

public class MongoDbContext
{
    private readonly IMongoDatabase _database;

    public MongoDbContext(MongoDbSettings settings)
    {
        var client = new MongoClient(settings.ConnectionString);
        _database = client.GetDatabase(settings.DatabaseName);
    }

    public IMongoCollection<T> GetCollection<T>(string collectionName)
    {
        return _database.GetCollection<T>(collectionName);
    }
}
```

### Step 5: Implement MongoDB Document Models

**File**: `src/CustomerManagement.Infrastructure/Persistence/MongoDB/Documents/CustomerDocument.cs`
```csharp
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace CustomerManagement.Infrastructure.Persistence.MongoDB.Documents;

public class CustomerDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public string Id { get; set; } = string.Empty;

    [BsonElement("firstName")]
    public string FirstName { get; set; } = string.Empty;

    [BsonElement("lastName")]
    public string LastName { get; set; } = string.Empty;

    [BsonElement("email")]
    public string Email { get; set; } = string.Empty;

    [BsonElement("phoneNumber")]
    [BsonIgnoreIfNull]
    public string? PhoneNumber { get; set; }

    [BsonElement("address")]
    [BsonIgnoreIfNull]
    public AddressDocument? Address { get; set; }

    [BsonElement("isActive")]
    public bool IsActive { get; set; }

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("updatedAt")]
    [BsonIgnoreIfNull]
    public DateTime? UpdatedAt { get; set; }
}

public class AddressDocument
{
    [BsonElement("street")]
    public string Street { get; set; } = string.Empty;

    [BsonElement("city")]
    public string City { get; set; } = string.Empty;

    [BsonElement("state")]
    public string State { get; set; } = string.Empty;

    [BsonElement("zipCode")]
    public string ZipCode { get; set; } = string.Empty;

    [BsonElement("country")]
    public string Country { get; set; } = string.Empty;
}
```

Create the Documents folder:
```bash
mkdir -p src/CustomerManagement.Infrastructure/Persistence/MongoDB/Documents
```

### Step 6: Implement Document Mappers

**File**: `src/CustomerManagement.Infrastructure/Persistence/MongoDB/Mappers/CustomerMapper.cs`
```csharp
using CustomerManagement.Domain.Entities;
using CustomerManagement.Domain.ValueObjects;
using CustomerManagement.Infrastructure.Persistence.MongoDB.Documents;

namespace CustomerManagement.Infrastructure.Persistence.MongoDB.Mappers;

public static class CustomerMapper
{
    public static CustomerDocument ToDocument(this Customer customer)
    {
        return new CustomerDocument
        {
            Id = customer.Id,
            FirstName = customer.FirstName,
            LastName = customer.LastName,
            Email = customer.Email.Value,
            PhoneNumber = customer.PhoneNumber?.Value,
            Address = customer.Address?.ToDocument(),
            IsActive = customer.IsActive,
            CreatedAt = customer.CreatedAt,
            UpdatedAt = customer.UpdatedAt
        };
    }

    public static Customer ToDomain(this CustomerDocument document)
    {
        var email = Email.Create(document.Email);
        var phoneNumber = string.IsNullOrWhiteSpace(document.PhoneNumber)
            ? null
            : PhoneNumber.Create(document.PhoneNumber);
        var address = document.Address?.ToDomain();

        // Use reflection to create customer with existing ID and dates
        var customer = (Customer)Activator.CreateInstance(
            typeof(Customer),
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
            null,
            new object[0],
            null)!;

        // Set properties using reflection
        var idProperty = typeof(Customer).GetProperty("Id")!;
        idProperty.SetValue(customer, document.Id);

        var createdAtField = typeof(Customer).GetProperty("CreatedAt")!;
        createdAtField.SetValue(customer, document.CreatedAt);

        var updatedAtField = typeof(Customer).GetProperty("UpdatedAt")!;
        updatedAtField.SetValue(customer, document.UpdatedAt);

        // Use Update method to set other properties
        customer.Update(
            document.FirstName,
            document.LastName,
            email,
            phoneNumber,
            address
        );

        if (!document.IsActive)
        {
            customer.Deactivate();
        }

        return customer;
    }

    private static AddressDocument? ToDocument(this Address? address)
    {
        if (address == null) return null;

        return new AddressDocument
        {
            Street = address.Street,
            City = address.City,
            State = address.State,
            ZipCode = address.ZipCode,
            Country = address.Country
        };
    }

    private static Address? ToDomain(this AddressDocument? document)
    {
        if (document == null) return null;

        return Address.Create(
            document.Street,
            document.City,
            document.State,
            document.ZipCode,
            document.Country
        );
    }
}
```

Create the Mappers folder:
```bash
mkdir -p src/CustomerManagement.Infrastructure/Persistence/MongoDB/Mappers
```

### Step 7: Implement Customer Repository

**File**: `src/CustomerManagement.Infrastructure/Persistence/MongoDB/Repositories/CustomerRepository.cs`
```csharp
using CustomerManagement.Domain.Entities;
using CustomerManagement.Domain.Repositories;
using CustomerManagement.Infrastructure.Persistence.MongoDB.Context;
using CustomerManagement.Infrastructure.Persistence.MongoDB.Documents;
using CustomerManagement.Infrastructure.Persistence.MongoDB.Mappers;
using MongoDB.Driver;

namespace CustomerManagement.Infrastructure.Persistence.MongoDB.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private readonly IMongoCollection<CustomerDocument> _collection;

    public CustomerRepository(MongoDbContext context, MongoDbSettings settings)
    {
        _collection = context.GetCollection<CustomerDocument>(settings.CustomersCollectionName);

        // Create indexes
        CreateIndexes();
    }

    private void CreateIndexes()
    {
        // Create unique index on email
        var emailIndexKeys = Builders<CustomerDocument>.IndexKeys.Ascending(c => c.Email);
        var emailIndexOptions = new CreateIndexOptions { Unique = true };
        var emailIndexModel = new CreateIndexModel<CustomerDocument>(emailIndexKeys, emailIndexOptions);

        // Create index on isActive
        var activeIndexKeys = Builders<CustomerDocument>.IndexKeys.Ascending(c => c.IsActive);
        var activeIndexModel = new CreateIndexModel<CustomerDocument>(activeIndexKeys);

        _collection.Indexes.CreateMany(new[] { emailIndexModel, activeIndexModel });
    }

    public async Task<Customer?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var filter = Builders<CustomerDocument>.Filter.Eq(c => c.Id, id);
        var document = await _collection.Find(filter).FirstOrDefaultAsync(cancellationToken);

        return document?.ToDomain();
    }

    public async Task<IEnumerable<Customer>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var documents = await _collection.Find(_ => true).ToListAsync(cancellationToken);
        return documents.Select(d => d.ToDomain());
    }

    public async Task<Customer?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var filter = Builders<CustomerDocument>.Filter.Eq(c => c.Email, email.ToLowerInvariant());
        var document = await _collection.Find(filter).FirstOrDefaultAsync(cancellationToken);

        return document?.ToDomain();
    }

    public async Task AddAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        var document = customer.ToDocument();
        await _collection.InsertOneAsync(document, null, cancellationToken);
    }

    public async Task UpdateAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        var document = customer.ToDocument();
        var filter = Builders<CustomerDocument>.Filter.Eq(c => c.Id, customer.Id);
        await _collection.ReplaceOneAsync(filter, document, new ReplaceOptions(), cancellationToken);
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var filter = Builders<CustomerDocument>.Filter.Eq(c => c.Id, id);
        await _collection.DeleteOneAsync(filter, cancellationToken);
    }

    public async Task<bool> ExistsAsync(string id, CancellationToken cancellationToken = default)
    {
        var filter = Builders<CustomerDocument>.Filter.Eq(c => c.Id, id);
        var count = await _collection.CountDocumentsAsync(filter, null, cancellationToken);
        return count > 0;
    }
}
```

### Step 8: Create Dependency Injection Extension

**File**: `src/CustomerManagement.Infrastructure/DependencyInjection.cs`
```csharp
using CustomerManagement.Domain.Repositories;
using CustomerManagement.Infrastructure.Persistence.MongoDB;
using CustomerManagement.Infrastructure.Persistence.MongoDB.Context;
using CustomerManagement.Infrastructure.Persistence.MongoDB.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // MongoDB Configuration
        var mongoSettings = configuration.GetSection("MongoDbSettings").Get<MongoDbSettings>()
            ?? new MongoDbSettings();

        services.AddSingleton(mongoSettings);
        services.AddSingleton<MongoDbContext>();

        // Repositories
        services.AddScoped<ICustomerRepository, CustomerRepository>();

        return services;
    }
}
```

### Step 9: Add Microsoft.Extensions.Configuration NuGet Packages
```bash
# Add required packages for DI
dotnet add src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj package Microsoft.Extensions.DependencyInjection.Abstractions
dotnet add src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj package Microsoft.Extensions.Configuration.Abstractions
dotnet add src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj package Microsoft.Extensions.Configuration.Binder
```

## Technical Requirements

1. **Target Framework**: .NET 8.0
2. **Dependencies**:
   - Domain project (project reference)
   - MongoDB.Driver (NuGet package)
   - Microsoft.Extensions.* (for DI)
3. **MongoDB Version**: Compatible with MongoDB 4.x+
4. **Indexes**: Create unique index on email, index on isActive
5. **Document Mapping**: Proper conversion between domain entities and MongoDB documents

## Acceptance Criteria

- [ ] Infrastructure project builds successfully
- [ ] MongoDB.Driver package installed (version 2.x or later)
- [ ] MongoDbSettings configuration class created
- [ ] MongoDbContext implemented for database access
- [ ] CustomerDocument and AddressDocument models created with proper BSON attributes
- [ ] CustomerMapper with ToDocument and ToDomain methods implemented
- [ ] CustomerRepository implementing ICustomerRepository with all methods:
  - GetByIdAsync
  - GetAllAsync
  - GetByEmailAsync
  - AddAsync
  - UpdateAsync
  - DeleteAsync
  - ExistsAsync
- [ ] MongoDB indexes created (unique on email, index on isActive)
- [ ] DependencyInjection extension method implemented
- [ ] Repository properly converts between domain entities and documents
- [ ] Email stored in lowercase for case-insensitive queries
- [ ] Proper error handling for MongoDB operations

## Testing Instructions

```bash
# Build the infrastructure project
dotnet build src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj

# Verify MongoDB.Driver package is installed
cat src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj | grep MongoDB.Driver

# Should show MongoDB.Driver package reference
```

## Handoff

**What the next agents need from this task:**
- **Agent 5 (API Layer)**: Will use DependencyInjection.AddInfrastructure() to register MongoDB services

**Key Files for Reference:**
- `src/CustomerManagement.Infrastructure/DependencyInjection.cs` - Service registration
- `src/CustomerManagement.Infrastructure/Persistence/MongoDB/MongoDbSettings.cs` - Configuration model
- `src/CustomerManagement.Infrastructure/Persistence/MongoDB/Repositories/CustomerRepository.cs` - Repository implementation

**Configuration Needed in API:**
```json
{
  "MongoDbSettings": {
    "ConnectionString": "mongodb://mongodb:27017",
    "DatabaseName": "CustomerManagementDb",
    "CustomersCollectionName": "Customers"
  }
}
```

## Notes

- Repository pattern isolates domain from persistence concerns
- MongoDB documents separate from domain entities (no infrastructure leakage)
- Proper mapping ensures domain model integrity
- Indexes improve query performance
- Connection string configurable for different environments (local, Docker, production)
- Email uniqueness enforced at database level
- Repository handles all MongoDB-specific operations (filters, updates, etc.)
