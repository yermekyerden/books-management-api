using Testcontainers.DynamoDb;
using Xunit;

namespace BooksManagement.Api.IntegrationTests.Infrastructure.DynamoDb;

public sealed class DynamoDbFixture : IAsyncLifetime
{
    private readonly DynamoDbContainer _container = new DynamoDbBuilder(
        "amazon/dynamodb-local:2.2.1"
    ).Build();

    public string Endpoint => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }
}
