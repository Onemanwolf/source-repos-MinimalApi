using CustomerManagement.Domain.Entities;
using CustomerManagement.Domain.Repositories;
using CustomerManagement.Infrastructure.MongoDB.Context;
using CustomerManagement.Infrastructure.MongoDB.Mappers;
using MongoDB.Driver;

namespace CustomerManagement.Infrastructure.MongoDB.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private readonly MongoDbContext _context;

    public CustomerRepository(MongoDbContext context)
    {
        _context = context;
    }

    public async Task<Customer?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var document = await _context.Customers
            .Find(c => c.Id == id)
            .FirstOrDefaultAsync(cancellationToken);

        return document != null ? CustomerMapper.ToDomain(document) : null;
    }

    public async Task<IEnumerable<Customer>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var documents = await _context.Customers
            .Find(_ => true)
            .ToListAsync(cancellationToken);

        return documents.Select(CustomerMapper.ToDomain);
    }

    public async Task<Customer?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var document = await _context.Customers
            .Find(c => c.Email == email.ToLowerInvariant())
            .FirstOrDefaultAsync(cancellationToken);

        return document != null ? CustomerMapper.ToDomain(document) : null;
    }

    public async Task AddAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        var document = CustomerMapper.ToDocument(customer);
        await _context.Customers.InsertOneAsync(document, cancellationToken: cancellationToken);
    }

    public async Task UpdateAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        var document = CustomerMapper.ToDocument(customer);
        await _context.Customers.ReplaceOneAsync(
            c => c.Id == customer.Id,
            document,
            cancellationToken: cancellationToken
        );
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        await _context.Customers.DeleteOneAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsAsync(string id, CancellationToken cancellationToken = default)
    {
        var count = await _context.Customers.CountDocumentsAsync(c => c.Id == id, cancellationToken: cancellationToken);
        return count > 0;
    }
}
