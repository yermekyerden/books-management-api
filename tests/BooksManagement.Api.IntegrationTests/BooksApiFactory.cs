using Amazon.DynamoDBv2;
using Amazon.SQS;
using BooksManagement.Api.Auditing;
using BooksManagement.Api.Books;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BooksManagement.Api.IntegrationTests;

internal sealed class BooksApiFactory(IBookService service) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");

        builder.ConfigureAppConfiguration(
            (_, configuration) =>
                configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["DynamoDb:TableName"] = "test-books",
                        ["Sqs:QueueUrl"] = "https://example.invalid/audit-queue",
                    }
                )
        );

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IAmazonDynamoDB>();
            services.RemoveAll<IAmazonSQS>();
            services.RemoveAll<IBookRepository>();
            services.RemoveAll<IAuditPublisher>();
            services.RemoveAll<IBookService>();

            services.AddSingleton(service);
        });
    }
}
