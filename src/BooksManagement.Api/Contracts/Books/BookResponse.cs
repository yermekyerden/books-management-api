namespace BooksManagement.Api.Contracts.Books;

public sealed record BookResponse(string Isbn, string Title, string Description);
