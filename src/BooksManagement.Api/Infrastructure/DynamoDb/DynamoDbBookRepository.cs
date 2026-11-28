using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using BooksManagement.Api.Books;
using Microsoft.Extensions.Options;

namespace BooksManagement.Api.Infrastructure.DynamoDb;

public sealed class DynamoDbBookRepository(
    IAmazonDynamoDB client,
    IOptions<DynamoDbOptions> options
) : IBookRepository
{
    private readonly string _tableName = options.Value.TableName;

    public async Task<bool> CreateAsync(Book book, CancellationToken cancellationToken)
    {
        var request = new PutItemRequest
        {
            TableName = _tableName,
            Item = MapToItem(book),
            ConditionExpression = "attribute_not_exists(ISBN)",
        };

        try
        {
            await client.PutItemAsync(request, cancellationToken);
            return true;
        }
        catch (ConditionalCheckFailedException)
        {
            return false;
        }
    }

    public async Task<Book?> GetAsync(string isbn, CancellationToken cancellationToken)
    {
        var request = new GetItemRequest
        {
            TableName = _tableName,
            Key = CreateKey(isbn),
            ConsistentRead = true,
        };

        var response = await client.GetItemAsync(request, cancellationToken);

        return response.Item is { Count: > 0 } ? MapToBook(response.Item) : null;
    }

    public async Task<BookPage> ListAsync(
        int limit,
        string? cursor,
        CancellationToken cancellationToken
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);

        var request = new ScanRequest { TableName = _tableName, Limit = limit };

        if (cursor is not null)
        {
            request.ExclusiveStartKey = CreateKey(cursor);
        }

        var response = await client.ScanAsync(request, cancellationToken);

        var books = new List<Book>();

        if (response.Items is not null)
        {
            foreach (var item in response.Items)
            {
                books.Add(MapToBook(item));
            }
        }

        string? nextCursor = null;

        if (response.LastEvaluatedKey is { Count: > 0 } key)
        {
            nextCursor = key["ISBN"].S;
        }

        return new BookPage(books, nextCursor);
    }

    public async Task<Book?> UpdateAsync(Book book, CancellationToken cancellationToken)
    {
        var request = new UpdateItemRequest
        {
            TableName = _tableName,
            Key = CreateKey(book.Isbn),
            ConditionExpression = "attribute_exists(ISBN)",
            UpdateExpression = "SET #title = :title, #description = :description",
            ExpressionAttributeNames = new()
            {
                ["#title"] = "Title",
                ["#description"] = "Description",
            },
            ExpressionAttributeValues = new()
            {
                [":title"] = new AttributeValue { S = book.Title },
                [":description"] = new AttributeValue { S = book.Description },
            },
            ReturnValues = ReturnValue.ALL_OLD,
        };

        try
        {
            var response = await client.UpdateItemAsync(request, cancellationToken);

            return MapToBook(response.Attributes);
        }
        catch (ConditionalCheckFailedException)
        {
            return null;
        }
    }

    public async Task<Book?> DeleteAsync(string isbn, CancellationToken cancellationToken)
    {
        var request = new DeleteItemRequest
        {
            TableName = _tableName,
            Key = CreateKey(isbn),
            ReturnValues = ReturnValue.ALL_OLD,
        };

        var response = await client.DeleteItemAsync(request, cancellationToken);

        return response.Attributes is { Count: > 0 } ? MapToBook(response.Attributes) : null;
    }

    private static Dictionary<string, AttributeValue> CreateKey(string isbn)
    {
        return new() { ["ISBN"] = new AttributeValue { S = isbn } };
    }

    private static Dictionary<string, AttributeValue> MapToItem(Book book)
    {
        return new()
        {
            ["ISBN"] = new AttributeValue { S = book.Isbn },
            ["Title"] = new AttributeValue { S = book.Title },
            ["Description"] = new AttributeValue { S = book.Description },
        };
    }

    private static Book MapToBook(Dictionary<string, AttributeValue> item)
    {
        return new Book(item["ISBN"].S, item["Title"].S, item["Description"].S);
    }
}
