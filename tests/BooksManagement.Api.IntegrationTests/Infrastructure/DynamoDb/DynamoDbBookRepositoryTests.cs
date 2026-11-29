using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Amazon.Runtime;
using BooksManagement.Api.Books;
using BooksManagement.Api.Infrastructure.DynamoDb;
using Microsoft.Extensions.Options;
using Xunit;

namespace BooksManagement.Api.IntegrationTests.Infrastructure.DynamoDb;

public sealed class DynamoDbBookRepositoryTests : IClassFixture<DynamoDbFixture>, IAsyncLifetime
{
    private readonly AmazonDynamoDBClient _client;
    private readonly DynamoDbBookRepository _repository;
    private readonly string _tableName = $"books-{Guid.NewGuid():N}";

    public DynamoDbBookRepositoryTests(DynamoDbFixture fixture)
    {
        var credentials = new BasicAWSCredentials("local", "local");

        var configuration = new AmazonDynamoDBConfig
        {
            ServiceURL = fixture.Endpoint,
            AuthenticationRegion = "ap-southeast-2",
        };

        _client = new AmazonDynamoDBClient(credentials, configuration);

        var options = Options.Create(new DynamoDbOptions { TableName = _tableName });

        _repository = new DynamoDbBookRepository(_client, options);
    }

    public async Task InitializeAsync()
    {
        var request = new CreateTableRequest
        {
            TableName = _tableName,
            BillingMode = BillingMode.PAY_PER_REQUEST,
            AttributeDefinitions =
            [
                new AttributeDefinition
                {
                    AttributeName = "ISBN",
                    AttributeType = ScalarAttributeType.S,
                },
            ],
            KeySchema = [new KeySchemaElement { AttributeName = "ISBN", KeyType = KeyType.HASH }],
        };

        await _client.CreateTableAsync(request);
    }

    public Task DisposeAsync()
    {
        _client.Dispose();

        return Task.CompletedTask;
    }

    [Fact]
    public async Task CreateAsync_WhenBookDoesNotExist_PersistsBook()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        var result = await _repository.CreateAsync(book, CancellationToken.None);

        Assert.True(result);

        var item = await ReadItemAsync(book.Isbn);

        Assert.Equal(book.Isbn, item["ISBN"].S);
        Assert.Equal(book.Title, item["Title"].S);
        Assert.Equal(book.Description, item["Description"].S);
    }

    [Fact]
    public async Task CreateAsync_WhenBookAlreadyExists_DoesNotOverwriteBook()
    {
        var originalBook = new Book("9780132350884", "Original title", "Original description");

        var duplicateBook = originalBook with
        {
            Title = "Duplicate title",
            Description = "Duplicate description",
        };

        await SeedBookAsync(originalBook);

        var result = await _repository.CreateAsync(duplicateBook, CancellationToken.None);

        Assert.False(result);

        var item = await ReadItemAsync(originalBook.Isbn);

        Assert.Equal(originalBook.Title, item["Title"].S);
        Assert.Equal(originalBook.Description, item["Description"].S);
    }

    [Fact]
    public async Task CreateAsync_WhenConcurrentRequestsUseSameIsbn_CreatesOnlyOneBook()
    {
        var firstBook = new Book("9780132350884", "First title", "First description");
        var secondBook = new Book("9780132350884", "Second title", "Second description");

        var results = await Task.WhenAll(
            _repository.CreateAsync(firstBook, CancellationToken.None),
            _repository.CreateAsync(secondBook, CancellationToken.None)
        );

        Assert.NotEqual(results[0], results[1]);

        var expectedBook = results[0] ? firstBook : secondBook;
        var item = await ReadItemAsync(expectedBook.Isbn);

        Assert.Equal(expectedBook.Title, item["Title"].S);
        Assert.Equal(expectedBook.Description, item["Description"].S);
    }

    [Fact]
    public async Task GetAsync_WhenBookExists_ReturnsBook()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        await SeedBookAsync(book);

        var result = await _repository.GetAsync(book.Isbn, CancellationToken.None);

        Assert.Equal(book, result);
    }

    [Fact]
    public async Task GetAsync_WhenBookDoesNotExist_ReturnsNull()
    {
        var isbn = "9780132350884";

        var result = await _repository.GetAsync(isbn, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task ListAsync_WhenTableIsEmpty_ReturnsEmptyPage()
    {
        var result = await _repository.ListAsync(10, null, CancellationToken.None);

        Assert.Empty(result.Items);
        Assert.Null(result.NextCursor);
    }

    [Fact]
    public async Task ListAsync_WhenMultiplePagesExist_ReturnsAllBooksWithoutDuplicates()
    {
        var firstBook = new Book("9780132350884", "Clean Code", "Software craftsmanship");
        var secondBook = new Book(
            "9780201616224",
            "The Pragmatic Programmer",
            "Software development"
        );
        var thirdBook = new Book("9780134494166", "Clean Architecture", "Software architecture");

        await SeedBookAsync(firstBook);
        await SeedBookAsync(secondBook);
        await SeedBookAsync(thirdBook);

        var books = new List<Book>();
        string? cursor = null;

        for (var pageNumber = 0; pageNumber < 4; pageNumber++)
        {
            var page = await _repository.ListAsync(1, cursor, CancellationToken.None);

            Assert.InRange(page.Items.Count, 0, 1);

            if (pageNumber == 0)
            {
                Assert.NotNull(page.NextCursor);
            }

            books.AddRange(page.Items);
            cursor = page.NextCursor;

            if (cursor is null)
            {
                break;
            }
        }

        Assert.Null(cursor);
        Assert.Equal(3, books.Count);
        Assert.Contains(firstBook, books);
        Assert.Contains(secondBook, books);
        Assert.Contains(thirdBook, books);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task ListAsync_WhenLimitIsInvalid_ThrowsException(int limit)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _repository.ListAsync(limit, null, CancellationToken.None)
        );
    }

    [Fact]
    public async Task UpdateAsync_WhenBookExists_ReturnsPreviousBookAndPersistsChanges()
    {
        var previousBook = new Book("9780132350884", "Original title", "Original description");

        var updatedBook = previousBook with
        {
            Title = "Updated title",
            Description = "Updated description",
        };

        await SeedBookAsync(previousBook);

        var result = await _repository.UpdateAsync(updatedBook, CancellationToken.None);

        Assert.Equal(previousBook, result);

        var item = await ReadItemAsync(updatedBook.Isbn);

        Assert.Equal(updatedBook.Isbn, item["ISBN"].S);
        Assert.Equal(updatedBook.Title, item["Title"].S);
        Assert.Equal(updatedBook.Description, item["Description"].S);
    }

    [Fact]
    public async Task UpdateAsync_WhenBookDoesNotExist_DoesNotCreateBook()
    {
        var book = new Book("9780132350884", "Updated title", "Updated description");

        var result = await _repository.UpdateAsync(book, CancellationToken.None);

        Assert.Null(result);
        Assert.Empty(await ReadItemAsync(book.Isbn));
    }

    [Fact]
    public async Task DeleteAsync_WhenBookExists_ReturnsDeletedBookAndRemovesItem()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        await SeedBookAsync(book);

        var result = await _repository.DeleteAsync(book.Isbn, CancellationToken.None);

        Assert.Equal(book, result);
        Assert.Empty(await ReadItemAsync(book.Isbn));
    }

    [Fact]
    public async Task DeleteAsync_WhenBookDoesNotExist_ReturnsNull()
    {
        var isbn = "9780132350884";

        var result = await _repository.DeleteAsync(isbn, CancellationToken.None);

        Assert.Null(result);
    }

    private async Task SeedBookAsync(Book book)
    {
        var request = new PutItemRequest
        {
            TableName = _tableName,
            Item = new()
            {
                ["ISBN"] = new AttributeValue { S = book.Isbn },
                ["Title"] = new AttributeValue { S = book.Title },
                ["Description"] = new AttributeValue { S = book.Description },
            },
        };

        await _client.PutItemAsync(request);
    }

    private async Task<Dictionary<string, AttributeValue>> ReadItemAsync(string isbn)
    {
        var request = new GetItemRequest
        {
            TableName = _tableName,
            Key = new() { ["ISBN"] = new AttributeValue { S = isbn } },
            ConsistentRead = true,
        };

        var response = await _client.GetItemAsync(request);

        return response.Item ?? [];
    }
}
