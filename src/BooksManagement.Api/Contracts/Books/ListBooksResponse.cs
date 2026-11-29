namespace BooksManagement.Api.Contracts.Books;

public sealed record ListBooksResponse(IReadOnlyList<BookResponse> Items, string? NextCursor);
