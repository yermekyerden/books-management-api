namespace BooksManagement.Api.Infrastructure.DynamoDb;

public sealed class DynamoDbOptions
{
    public const string SectionName = "DynamoDb";

    public string TableName { get; init; } = string.Empty;
}
