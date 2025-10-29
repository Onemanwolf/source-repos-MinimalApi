using CustomerManagement.Application.DTOs;
using CustomerManagement.Application.Interfaces;

namespace CustomerManagement.API.Endpoints;

public static class CustomerEndpoints
{
    public static void MapCustomerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/customers")
            .WithTags("Customers");

        group.MapPost("/", async (CreateCustomerRequest request, ICustomerService service, CancellationToken ct) =>
        {
            var result = await service.CreateCustomerAsync(request, ct);
            return result.IsSuccess
                ? Results.Created($"/api/customers/{result.Value!.Id}", result.Value)
                : Results.BadRequest(new { error = result.Error });
        })
        .WithName("CreateCustomer")
        .WithSummary("Create a new customer")
        .WithDescription("Creates a new customer and publishes a creation event to Kafka")
        .Produces<CustomerDto>(StatusCodes.Status201Created)
        .Produces<object>(StatusCodes.Status400BadRequest);

        group.MapGet("/", async (ICustomerService service, CancellationToken ct) =>
        {
            var result = await service.GetAllCustomersAsync(ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.BadRequest(new { error = result.Error });
        })
        .WithName("GetAllCustomers")
        .WithSummary("Get all customers")
        .WithDescription("Retrieves all customers from the database")
        .Produces<IEnumerable<CustomerDto>>(StatusCodes.Status200OK);

        group.MapGet("/{id}", async (string id, ICustomerService service, CancellationToken ct) =>
        {
            var result = await service.GetCustomerByIdAsync(id, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.NotFound(new { error = result.Error });
        })
        .WithName("GetCustomerById")
        .WithSummary("Get customer by ID")
        .WithDescription("Retrieves a specific customer by their unique identifier")
        .Produces<CustomerDto>(StatusCodes.Status200OK)
        .Produces<object>(StatusCodes.Status404NotFound);

        group.MapPut("/{id}", async (string id, UpdateCustomerRequest request, ICustomerService service, CancellationToken ct) =>
        {
            var result = await service.UpdateCustomerAsync(id, request, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.BadRequest(new { error = result.Error });
        })
        .WithName("UpdateCustomer")
        .WithSummary("Update a customer")
        .WithDescription("Updates an existing customer's information")
        .Produces<CustomerDto>(StatusCodes.Status200OK)
        .Produces<object>(StatusCodes.Status400BadRequest);

        group.MapDelete("/{id}", async (string id, ICustomerService service, CancellationToken ct) =>
        {
            var result = await service.DeleteCustomerAsync(id, ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.NotFound(new { error = result.Error });
        })
        .WithName("DeleteCustomer")
        .WithSummary("Delete a customer")
        .WithDescription("Deletes a customer from the database")
        .Produces(StatusCodes.Status204NoContent)
        .Produces<object>(StatusCodes.Status404NotFound);
    }
}
