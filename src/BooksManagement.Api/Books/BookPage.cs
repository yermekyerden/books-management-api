namespace BooksManagement.Api.Books;

public sealed record BookPage(IReadOnlyList<Book> Items, string? NextCursor);
