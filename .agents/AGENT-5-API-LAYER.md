# Agent 5: API Layer - Minimal API & Swagger

## ⚠️ MANDATORY: Read Standards First

**Before starting this agent, you MUST read and understand:**
📋 **[MASTER-STANDARDS.md](./MASTER-STANDARDS.md)** - Clean Architecture, DDD, and .NET coding standards

This document defines the mandatory standards for:
- Clean Architecture principles and dependency rules
- Presentation Layer (API) requirements (DTOs, HTTP status codes, Swagger)
- .NET Minimal API patterns and conventions
- Security standards (CORS, input validation, error handling)
- Documentation standards (OpenAPI/Swagger)

**All code must comply with these standards.** Violations will be caught in Agent 7 (Quality Control).

---

## Objective
Implement the API Layer using .NET Minimal API with Swagger/OpenAPI documentation. This layer exposes HTTP endpoints for CRUD operations, handles dependency injection, and provides interactive API documentation.

## Context
The API Layer is the outermost layer of Clean Architecture:
- **HTTP Endpoints**: RESTful API using Minimal API pattern
- **Dependency Injection**: Configure all services and dependencies
- **Swagger/OpenAPI**: Interactive API documentation and testing
- **Error Handling**: Global exception handling and validation
- **Configuration**: Application settings and environment variables

## Dependencies
**Requires All Previous Agents Complete**:
- Agent 1: Domain layer
- Agent 2: Application layer (ICustomerService, DTOs)
- Agent 3: MongoDB infrastructure
- Agent 4: Kafka infrastructure

## Detailed Tasks

### Step 1: Create API Project
```bash
# Create API project (Minimal API)
dotnet new web -n CustomerManagement.API -o src/CustomerManagement.API
dotnet sln add src/CustomerManagement.API/CustomerManagement.API.csproj

# Add references to other projects
dotnet add src/CustomerManagement.API/CustomerManagement.API.csproj reference src/CustomerManagement.Application/CustomerManagement.Application.csproj
dotnet add src/CustomerManagement.API/CustomerManagement.API.csproj reference src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj

# Remove default Program.cs content (we'll rewrite it)
```

### Step 2: Add Required NuGet Packages
```bash
# Add Swagger/OpenAPI support
dotnet add src/CustomerManagement.API/CustomerManagement.API.csproj package Swashbuckle.AspNetCore

# Add health checks
dotnet add src/CustomerManagement.API/CustomerManagement.API.csproj package AspNetCore.HealthChecks.MongoDb
dotnet add src/CustomerManagement.API/CustomerManagement.API.csproj package AspNetCore.HealthChecks.Kafka
```

### Step 3: Create API Folder Structure
Create the following folder structure inside `src/CustomerManagement.API/`:
```
CustomerManagement.API/
├── Endpoints/
├── Middleware/
├── Extensions/
└── Properties/
```

### Step 4: Create Application Settings

**File**: `src/CustomerManagement.API/appsettings.json`
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "MongoDbSettings": {
    "ConnectionString": "mongodb://localhost:27017",
    "DatabaseName": "CustomerManagementDb",
    "CustomersCollectionName": "Customers"
  },
  "KafkaSettings": {
    "BootstrapServers": "localhost:9092",
    "ClientId": "customer-management-api",
    "MessageTimeoutMs": 10000,
    "EnableIdempotence": true
  }
}
```

**File**: `src/CustomerManagement.API/appsettings.Development.json`
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.AspNetCore": "Information"
    }
  }
}
```

**File**: `src/CustomerManagement.API/appsettings.Docker.json`
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "MongoDbSettings": {
    "ConnectionString": "mongodb://mongodb:27017",
    "DatabaseName": "CustomerManagementDb",
    "CustomersCollectionName": "Customers"
  },
  "KafkaSettings": {
    "BootstrapServers": "kafka:9092",
    "ClientId": "customer-management-api",
    "MessageTimeoutMs": 10000,
    "EnableIdempotence": true
  }
}
```

### Step 5: Implement Global Exception Handling Middleware

**File**: `src/CustomerManagement.API/Middleware/GlobalExceptionHandler.cs`
```csharp
using System.Net;
using System.Text.Json;

namespace CustomerManagement.API.Middleware;

public class GlobalExceptionHandler
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(RequestDelegate next, ILogger<GlobalExceptionHandler> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred");
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

        var response = new
        {
            StatusCode = context.Response.StatusCode,
            Message = "An error occurred while processing your request",
            Details = exception.Message
        };

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        return context.Response.WriteAsync(json);
    }
}
```

### Step 6: Implement Customer Endpoints

**File**: `src/CustomerManagement.API/Endpoints/CustomerEndpoints.cs`
```csharp
using CustomerManagement.Application.DTOs;
using CustomerManagement.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CustomerManagement.API.Endpoints;

public static class CustomerEndpoints
{
    public static void MapCustomerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/customers")
            .WithTags("Customers")
            .WithOpenApi();

        // POST /api/customers - Create a new customer
        group.MapPost("/", CreateCustomer)
            .WithName("CreateCustomer")
            .WithSummary("Create a new customer")
            .WithDescription("Creates a new customer and publishes a CustomerCreated event to Kafka")
            .Produces<CustomerDto>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);

        // GET /api/customers - Get all customers
        group.MapGet("/", GetAllCustomers)
            .WithName("GetAllCustomers")
            .WithSummary("Get all customers")
            .WithDescription("Retrieves a list of all customers")
            .Produces<IEnumerable<CustomerDto>>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);

        // GET /api/customers/{id} - Get customer by ID
        group.MapGet("/{id}", GetCustomerById)
            .WithName("GetCustomerById")
            .WithSummary("Get customer by ID")
            .WithDescription("Retrieves a specific customer by their ID")
            .Produces<CustomerDto>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);

        // PUT /api/customers/{id} - Update customer
        group.MapPut("/{id}", UpdateCustomer)
            .WithName("UpdateCustomer")
            .WithSummary("Update a customer")
            .WithDescription("Updates an existing customer's information")
            .Produces<CustomerDto>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);

        // DELETE /api/customers/{id} - Delete customer
        group.MapDelete("/{id}", DeleteCustomer)
            .WithName("DeleteCustomer")
            .WithSummary("Delete a customer")
            .WithDescription("Deletes a customer by their ID")
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> CreateCustomer(
        [FromBody] CreateCustomerRequest request,
        ICustomerService customerService,
        ILogger<Program> logger)
    {
        logger.LogInformation("Creating new customer with email: {Email}", request.Email);

        var result = await customerService.CreateAsync(request);

        if (!result.IsSuccess)
        {
            logger.LogWarning("Failed to create customer: {Error}", result.ErrorMessage);
            return Results.BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request",
                Detail = result.ErrorMessage
            });
        }

        logger.LogInformation("Customer created successfully with ID: {CustomerId}", result.Data!.Id);

        return Results.Created($"/api/customers/{result.Data!.Id}", result.Data);
    }

    private static async Task<IResult> GetAllCustomers(
        ICustomerService customerService,
        ILogger<Program> logger)
    {
        logger.LogInformation("Retrieving all customers");

        var result = await customerService.GetAllAsync();

        if (!result.IsSuccess)
        {
            logger.LogError("Failed to retrieve customers: {Error}", result.ErrorMessage);
            return Results.Problem(
                detail: result.ErrorMessage,
                statusCode: StatusCodes.Status500InternalServerError);
        }

        return Results.Ok(result.Data);
    }

    private static async Task<IResult> GetCustomerById(
        string id,
        ICustomerService customerService,
        ILogger<Program> logger)
    {
        logger.LogInformation("Retrieving customer with ID: {CustomerId}", id);

        var result = await customerService.GetByIdAsync(id);

        if (!result.IsSuccess)
        {
            logger.LogWarning("Customer not found: {CustomerId}", id);
            return Results.NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Not Found",
                Detail = result.ErrorMessage
            });
        }

        return Results.Ok(result.Data);
    }

    private static async Task<IResult> UpdateCustomer(
        string id,
        [FromBody] UpdateCustomerRequest request,
        ICustomerService customerService,
        ILogger<Program> logger)
    {
        logger.LogInformation("Updating customer with ID: {CustomerId}", id);

        var result = await customerService.UpdateAsync(id, request);

        if (!result.IsSuccess)
        {
            if (result.ErrorMessage!.Contains("not found"))
            {
                logger.LogWarning("Customer not found: {CustomerId}", id);
                return Results.NotFound(new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Not Found",
                    Detail = result.ErrorMessage
                });
            }

            logger.LogWarning("Failed to update customer: {Error}", result.ErrorMessage);
            return Results.BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request",
                Detail = result.ErrorMessage
            });
        }

        logger.LogInformation("Customer updated successfully: {CustomerId}", id);

        return Results.Ok(result.Data);
    }

    private static async Task<IResult> DeleteCustomer(
        string id,
        ICustomerService customerService,
        ILogger<Program> logger)
    {
        logger.LogInformation("Deleting customer with ID: {CustomerId}", id);

        var result = await customerService.DeleteAsync(id);

        if (!result.IsSuccess)
        {
            logger.LogWarning("Customer not found: {CustomerId}", id);
            return Results.NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Not Found",
                Detail = result.ErrorMessage
            });
        }

        logger.LogInformation("Customer deleted successfully: {CustomerId}", id);

        return Results.NoContent();
    }
}
```

### Step 7: Implement Swagger Configuration Extension

**File**: `src/CustomerManagement.API/Extensions/SwaggerExtensions.cs`
```csharp
using Microsoft.OpenApi.Models;

namespace CustomerManagement.API.Extensions;

public static class SwaggerExtensions
{
    public static IServiceCollection AddSwaggerConfiguration(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Customer Management API",
                Version = "v1",
                Description = "A Clean Architecture API for managing customers with MongoDB and Kafka integration",
                Contact = new OpenApiContact
                {
                    Name = "API Support",
                    Email = "support@customerapi.com"
                }
            });

            options.TagActionsBy(api =>
            {
                if (api.GroupName != null)
                {
                    return new[] { api.GroupName };
                }

                var controllerActionDescriptor = api.ActionDescriptor;
                if (controllerActionDescriptor != null)
                {
                    return new[] { "Customers" };
                }

                return new[] { "Default" };
            });

            options.DocInclusionPredicate((name, api) => true);
        });

        return services;
    }

    public static IApplicationBuilder UseSwaggerConfiguration(this IApplicationBuilder app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "Customer Management API v1");
            options.RoutePrefix = "swagger";
            options.DocumentTitle = "Customer Management API";
            options.DisplayRequestDuration();
        });

        return app;
    }
}
```

### Step 8: Implement Health Check Extension

**File**: `src/CustomerManagement.API/Extensions/HealthCheckExtensions.cs`
```csharp
using CustomerManagement.Infrastructure.Persistence.MongoDB;
using CustomerManagement.Infrastructure.Messaging.Kafka;

namespace CustomerManagement.API.Extensions;

public static class HealthCheckExtensions
{
    public static IServiceCollection AddHealthCheckConfiguration(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var mongoSettings = configuration.GetSection("MongoDbSettings").Get<MongoDbSettings>()
            ?? new MongoDbSettings();

        var kafkaSettings = configuration.GetSection("KafkaSettings").Get<KafkaSettings>()
            ?? new KafkaSettings();

        services.AddHealthChecks()
            .AddMongoDb(
                mongodbConnectionString: mongoSettings.ConnectionString,
                name: "mongodb",
                tags: new[] { "db", "mongodb" })
            .AddKafka(
                new Confluent.Kafka.ProducerConfig
                {
                    BootstrapServers = kafkaSettings.BootstrapServers
                },
                name: "kafka",
                tags: new[] { "messaging", "kafka" });

        return services;
    }
}
```

### Step 9: Implement Main Program.cs

**File**: `src/CustomerManagement.API/Program.cs`
```csharp
using CustomerManagement.API.Endpoints;
using CustomerManagement.API.Extensions;
using CustomerManagement.API.Middleware;
using CustomerManagement.Application.Interfaces;
using CustomerManagement.Application.Services;
using CustomerManagement.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Load environment-specific configuration
var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
builder.Configuration.AddJsonFile($"appsettings.{environment}.json", optional: true, reloadOnChange: true);

// Add services to the container
builder.Services.AddInfrastructure(builder.Configuration);

// Register Application Services
builder.Services.AddScoped<ICustomerService, CustomerService>();

// Add Swagger
builder.Services.AddSwaggerConfiguration();

// Add Health Checks
builder.Services.AddHealthCheckConfiguration(builder.Configuration);

// Add CORS (optional, for frontend integration)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseMiddleware<GlobalExceptionHandler>();

// Enable Swagger in all environments (can restrict to Development if needed)
app.UseSwaggerConfiguration();

// Enable CORS
app.UseCors("AllowAll");

// Map endpoints
app.MapCustomerEndpoints();

// Map health check endpoint
app.MapHealthChecks("/health");

// Root endpoint
app.MapGet("/", () => Results.Redirect("/swagger"))
    .ExcludeFromDescription();

app.Run();

// Make Program class accessible for testing
public partial class Program { }
```

### Step 10: Update Project File Properties

Ensure `src/CustomerManagement.API/CustomerManagement.API.csproj` has:
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <!-- References will be added by dotnet add reference commands -->

</Project>
```

## Technical Requirements

1. **Target Framework**: .NET 8.0
2. **Project Type**: Web (Minimal API)
3. **Dependencies**:
   - Application project
   - Infrastructure project
   - Swashbuckle.AspNetCore
   - Health check packages
4. **Swagger**: Enabled with comprehensive documentation
5. **Error Handling**: Global exception middleware
6. **Health Checks**: MongoDB and Kafka endpoints
7. **Logging**: Structured logging throughout

## Acceptance Criteria

- [ ] API project builds successfully
- [ ] All project references added (Application, Infrastructure)
- [ ] Swashbuckle.AspNetCore package installed
- [ ] Health check packages installed
- [ ] appsettings.json with MongoDB and Kafka configuration
- [ ] appsettings.Docker.json with Docker service names
- [ ] Global exception handler middleware implemented
- [ ] CustomerEndpoints with all 5 CRUD operations:
  - POST /api/customers (Create)
  - GET /api/customers (Get All)
  - GET /api/customers/{id} (Get By ID)
  - PUT /api/customers/{id} (Update)
  - DELETE /api/customers/{id} (Delete)
- [ ] Swagger configured with:
  - API title and description
  - OpenAPI documentation
  - Request/Response examples
- [ ] Health check endpoint at /health
- [ ] Root endpoint redirects to Swagger UI
- [ ] CORS policy configured
- [ ] Comprehensive logging in all endpoints
- [ ] Proper HTTP status codes (200, 201, 204, 400, 404, 500)
- [ ] ICustomerService registered in DI container
- [ ] Environment-specific configuration loading

## Testing Instructions

```bash
# Build the API project
dotnet build src/CustomerManagement.API/CustomerManagement.API.csproj

# Run the API locally (requires MongoDB and Kafka running)
dotnet run --project src/CustomerManagement.API/CustomerManagement.API.csproj

# API should be available at http://localhost:5000
# Swagger UI at http://localhost:5000/swagger
# Health check at http://localhost:5000/health
```

## Handoff

**What the next agent needs from this task:**
- **Agent 6 (Docker)**: Needs API project to containerize and include in docker-compose

**Key Files for Reference:**
- `src/CustomerManagement.API/CustomerManagement.API.csproj` - Project file for Docker build
- `src/CustomerManagement.API/appsettings.Docker.json` - Docker environment configuration
- `src/CustomerManagement.API/Program.cs` - Application entry point

**API Endpoints:**
- `POST /api/customers` - Create customer
- `GET /api/customers` - Get all customers
- `GET /api/customers/{id}` - Get customer by ID
- `PUT /api/customers/{id}` - Update customer
- `DELETE /api/customers/{id}` - Delete customer
- `GET /health` - Health check
- `GET /swagger` - Swagger UI

## Notes

- Minimal API pattern for lightweight, high-performance endpoints
- Swagger UI provides interactive testing interface
- Global exception handler ensures consistent error responses
- Health checks enable container orchestration readiness probes
- Environment-specific configuration supports local and Docker environments
- CORS enabled for frontend integration
- All endpoints return proper HTTP status codes
- Logging provides observability and debugging
- ICustomerService abstraction enables testing
