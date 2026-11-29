using System.ComponentModel.DataAnnotations;
using BooksManagement.Api.Books;
using BooksManagement.Api.Contracts.Books;
using BooksManagement.Api.Contracts.Validation;
using Microsoft.AspNetCore.Mvc;

namespace BooksManagement.Api.Controllers;

[ApiController]
[Route("books")]
[RequestSizeLimit(128 * 1024)]
public sealed class BooksController(IBookService service) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<BookResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookResponse>> CreateAsync(
        [FromBody] CreateBookRequest request,
        CancellationToken cancellationToken
    )
    {
        var book = new Book(Isbn.Normalize(request.Isbn), request.Title, request.Description);

        var created = await service.CreateAsync(book, cancellationToken);

        return created
            ? CreatedAtRoute(nameof(GetByIsbnAsync), new { isbn = book.Isbn }, MapToResponse(book))
            : Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "A book with this ISBN already exists."
            );
    }

    [HttpGet("{isbn}", Name = nameof(GetByIsbnAsync))]
    [ProducesResponseType<BookResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookResponse>> GetByIsbnAsync(
        [FromRoute, Required, ValidIsbn] string isbn,
        CancellationToken cancellationToken
    )
    {
        var book = await service.GetAsync(Isbn.Normalize(isbn), cancellationToken);

        return book is not null
            ? Ok(MapToResponse(book))
            : Problem(statusCode: StatusCodes.Status404NotFound, title: "Book not found.");
    }

    [HttpGet]
    [ProducesResponseType<ListBooksResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ListBooksResponse>> ListAsync(
        [FromQuery] ListBooksRequest request,
        CancellationToken cancellationToken
    )
    {
        var page = await service.ListAsync(request.Limit, request.Cursor, cancellationToken);

        var books = new List<BookResponse>();

        foreach (var book in page.Items)
        {
            books.Add(MapToResponse(book));
        }

        var response = new ListBooksResponse(books, page.NextCursor);

        return Ok(response);
    }

    [HttpPut("{isbn}")]
    [ProducesResponseType<BookResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookResponse>> UpdateAsync(
        [FromRoute, Required, ValidIsbn] string isbn,
        [FromBody] UpdateBookRequest request,
        CancellationToken cancellationToken
    )
    {
        var book = new Book(Isbn.Normalize(isbn), request.Title, request.Description);

        var updatedBook = await service.UpdateAsync(book, cancellationToken);

        return updatedBook is not null
            ? Ok(MapToResponse(updatedBook))
            : Problem(statusCode: StatusCodes.Status404NotFound, title: "Book not found.");
    }

    [HttpDelete("{isbn}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(
        [FromRoute, Required, ValidIsbn] string isbn,
        CancellationToken cancellationToken
    )
    {
        var deleted = await service.DeleteAsync(Isbn.Normalize(isbn), cancellationToken);

        return deleted
            ? NoContent()
            : Problem(statusCode: StatusCodes.Status404NotFound, title: "Book not found.");
    }

    private static BookResponse MapToResponse(Book book)
    {
        return new BookResponse(book.Isbn, book.Title, book.Description);
    }
}
