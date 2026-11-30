using System.Net;
using System.Net.Http.Json;
using System.Text;
using BooksManagement.Api.Books;
using BooksManagement.Api.Contracts.Books;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace BooksManagement.Api.IntegrationTests.Controllers;

public sealed class BooksControllerTests : IDisposable
{
    private readonly IBookRepository _repository;
    private readonly BooksApiFactory _factory;
    private readonly HttpClient _client;

    public BooksControllerTests()
    {
        _repository = Substitute.For<IBookRepository>();
        _factory = new BooksApiFactory(_repository);
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task CreateAsync_WhenRequestIsValid_ReturnsCreatedBook()
    {
        var request = new CreateBookRequest(
            "978-0-13-235088-4",
            "Clean Code",
            "Software craftsmanship"
        );

        var book = new Book("9780132350884", request.Title, request.Description);

        _repository.CreateAsync(book, Arg.Any<CancellationToken>()).Returns(true);

        var response = await _client.PostAsJsonAsync("/books", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal(
            new Uri(_client.BaseAddress!, "/books/9780132350884"),
            new Uri(_client.BaseAddress!, response.Headers.Location)
        );

        var body = await response.Content.ReadFromJsonAsync<BookResponse>();

        Assert.Equal(new BookResponse(book.Isbn, book.Title, book.Description), body);

        await _repository.Received(1).CreateAsync(book, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_WhenBookAlreadyExists_ReturnsConflict()
    {
        var request = new CreateBookRequest(
            "9780132350884",
            "Clean Code",
            "Software craftsmanship"
        );

        var book = new Book(request.Isbn, request.Title, request.Description);

        _repository.CreateAsync(book, Arg.Any<CancellationToken>()).Returns(false);

        var response = await _client.PostAsJsonAsync("/books", request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("-------------------")]
    [InlineData("9780132350885")]
    [InlineData("invalid-isbn")]
    public async Task CreateAsync_WhenIsbnIsInvalid_ReturnsBadRequest(string isbn)
    {
        var request = new CreateBookRequest(isbn, "Clean Code", "Software craftsmanship");

        var response = await _client.PostAsJsonAsync("/books", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problem);
        Assert.NotEmpty(problem.Errors);
        Assert.Empty(_repository.ReceivedCalls());
    }

    [Theory]
    [InlineData("", "Description")]
    [InlineData("   ", "Description")]
    [InlineData("Title", "")]
    [InlineData("Title", "   ")]
    [InlineData(null, "Description")]
    [InlineData("Title", null)]
    public async Task CreateAsync_WhenRequiredFieldsAreInvalid_ReturnsBadRequest(
        string? title,
        string? description
    )
    {
        var request = new
        {
            isbn = "9780132350884",
            title,
            description,
        };

        var response = await _client.PostAsJsonAsync("/books", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_repository.ReceivedCalls());
    }

    [Fact]
    public async Task CreateAsync_WhenTitleIsTooLong_ReturnsBadRequest()
    {
        var request = new CreateBookRequest(
            "9780132350884",
            new string('A', 201),
            "Software craftsmanship"
        );

        var response = await _client.PostAsJsonAsync("/books", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_repository.ReceivedCalls());
    }

    [Fact]
    public async Task CreateAsync_WhenDescriptionIsTooLong_ReturnsBadRequest()
    {
        var request = new CreateBookRequest("9780132350884", "Clean Code", new string('A', 10001));

        var response = await _client.PostAsJsonAsync("/books", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_repository.ReceivedCalls());
    }

    [Fact]
    public async Task CreateAsync_WhenJsonIsMalformed_ReturnsBadRequest()
    {
        using var content = new StringContent("{", Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/books", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_repository.ReceivedCalls());
    }

    [Fact]
    public async Task GetByIsbnAsync_WhenBookExists_ReturnsBook()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        _repository.GetAsync(book.Isbn, Arg.Any<CancellationToken>()).Returns(book);

        var response = await _client.GetAsync("/books/0132350882");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<BookResponse>();

        Assert.Equal(new BookResponse(book.Isbn, book.Title, book.Description), body);

        await _repository.Received(1).GetAsync(book.Isbn, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetByIsbnAsync_WhenBookDoesNotExist_ReturnsNotFound()
    {
        var isbn = "9780132350884";

        _repository.GetAsync(isbn, Arg.Any<CancellationToken>()).Returns((Book?)null);

        var response = await _client.GetAsync($"/books/{isbn}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ListAsync_WhenParametersAreOmitted_UsesDefaultPageSize()
    {
        var page = new BookPage([], null);

        _repository.ListAsync(20, null, Arg.Any<CancellationToken>()).Returns(page);

        var response = await _client.GetAsync("/books");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ListBooksResponse>();

        Assert.NotNull(body);
        Assert.Empty(body.Items);
        Assert.Null(body.NextCursor);

        await _repository.Received(1).ListAsync(20, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ListAsync_WhenParametersAreProvided_ReturnsRequestedPage()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        var cursor = "9780201616224";
        var page = new BookPage([book], book.Isbn);

        _repository.ListAsync(1, cursor, Arg.Any<CancellationToken>()).Returns(page);

        var response = await _client.GetAsync($"/books?limit=1&cursor={cursor}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ListBooksResponse>();

        Assert.NotNull(body);

        Assert.Equal(
            new BookResponse(book.Isbn, book.Title, book.Description),
            Assert.Single(body.Items)
        );

        Assert.Equal(book.Isbn, body.NextCursor);
    }

    [Theory]
    [InlineData("?limit=0")]
    [InlineData("?limit=-1")]
    [InlineData("?limit=101")]
    [InlineData("?limit=invalid")]
    [InlineData("?cursor=invalid")]
    [InlineData("?cursor=9780132350885")]
    [InlineData("?cursor=978-0-13-235088-4")]
    [InlineData("?cursor=0132350882")]
    public async Task ListAsync_WhenParametersAreInvalid_ReturnsBadRequest(string query)
    {
        var response = await _client.GetAsync($"/books{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_repository.ReceivedCalls());
    }

    [Fact]
    public async Task UpdateAsync_WhenBookExists_ReturnsUpdatedBook()
    {
        var book = new Book("9780132350884", "Updated title", "Updated description");

        var request = new UpdateBookRequest(book.Title, book.Description);

        _repository.UpdateAsync(book, Arg.Any<CancellationToken>()).Returns(book);

        var response = await _client.PutAsJsonAsync("/books/0132350882", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<BookResponse>();

        Assert.Equal(new BookResponse(book.Isbn, book.Title, book.Description), body);

        await _repository.Received(1).UpdateAsync(book, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_WhenBookDoesNotExist_ReturnsNotFound()
    {
        var isbn = "9780132350884";
        var request = new UpdateBookRequest("Updated title", "Updated description");
        var book = new Book(isbn, request.Title, request.Description);

        _repository.UpdateAsync(book, Arg.Any<CancellationToken>()).Returns((Book?)null);

        var response = await _client.PutAsJsonAsync($"/books/{isbn}", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateAsync_WhenTitleIsInvalid_ReturnsBadRequest()
    {
        var request = new UpdateBookRequest("", "Updated description");

        var response = await _client.PutAsJsonAsync("/books/9780132350884", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_repository.ReceivedCalls());
    }

    [Fact]
    public async Task UpdateAsync_WhenRequestContainsIsbn_ReturnsBadRequest()
    {
        var request = new
        {
            isbn = "9780201616224",
            title = "Updated title",
            description = "Updated description",
        };

        var response = await _client.PutAsJsonAsync("/books/9780132350884", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_repository.ReceivedCalls());
    }

    [Fact]
    public async Task DeleteAsync_WhenBookExists_ReturnsNoContent()
    {
        var isbn = "9780132350884";

        _repository.DeleteAsync(isbn, Arg.Any<CancellationToken>()).Returns(true);

        var response = await _client.DeleteAsync("/books/0132350882");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());

        await _repository.Received(1).DeleteAsync(isbn, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_WhenBookDoesNotExist_ReturnsNotFound()
    {
        var isbn = "9780132350884";

        _repository.DeleteAsync(isbn, Arg.Any<CancellationToken>()).Returns(false);

        var response = await _client.DeleteAsync($"/books/{isbn}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task Request_WhenRouteIsbnIsInvalid_ReturnsBadRequest(string method)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), "/books/9780132350885");

        if (method == "PUT")
        {
            request.Content = JsonContent.Create(
                new UpdateBookRequest("Updated title", "Updated description")
            );
        }

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_repository.ReceivedCalls());
    }

    [Fact]
    public async Task Request_WhenUnexpectedExceptionOccurs_ReturnsInternalServerError()
    {
        var isbn = "9780132350884";

        _repository
            .GetAsync(isbn, Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException<Book?>(
                    new InvalidOperationException("Internal database failure")
                )
            );

        var response = await _client.GetAsync($"/books/{isbn}");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problem);
        Assert.Equal(500, problem.Status);

        var body = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain("Internal database failure", body);
    }

    [Fact]
    public async Task HealthAsync_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
