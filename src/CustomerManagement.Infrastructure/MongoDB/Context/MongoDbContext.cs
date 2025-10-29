using CustomerManagement.Infrastructure.MongoDB.Configuration;
using CustomerManagement.Infrastructure.MongoDB.Documents;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace CustomerManagement.Infrastructure.MongoDB.Context;

public class MongoDbContext
{
    private readonly IMongoDatabase _database;

    public MongoDbContext(IOptions<MongoDbSettings> settings)
    {
        var client = new MongoClient(settings.Value.ConnectionString);
        _database = client.GetDatabase(settings.Value.DatabaseName);

        Customers = _database.GetCollection<CustomerDocument>(settings.Value.CustomersCollectionName);

        // Create indexes
        CreateIndexes();
    }

    public IMongoCollection<CustomerDocument> Customers { get; }

    private void CreateIndexes()
    {
        // Unique index on email
        var emailIndexKeys = Builders<CustomerDocument>.IndexKeys.Ascending(c => c.Email);
        var emailIndexOptions = new CreateIndexOptions { Unique = true };
        var emailIndexModel = new CreateIndexModel<CustomerDocument>(emailIndexKeys, emailIndexOptions);
        Customers.Indexes.CreateOne(emailIndexModel);

        // Index on IsActive for filtering
        var isActiveIndexKeys = Builders<CustomerDocument>.IndexKeys.Ascending(c => c.IsActive);
        var isActiveIndexModel = new CreateIndexModel<CustomerDocument>(isActiveIndexKeys);
        Customers.Indexes.CreateOne(isActiveIndexModel);
    }
}
