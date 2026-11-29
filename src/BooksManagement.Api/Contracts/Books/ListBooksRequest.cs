using System.ComponentModel.DataAnnotations;
using BooksManagement.Api.Contracts.Validation;

namespace BooksManagement.Api.Contracts.Books;

public sealed record ListBooksRequest(
    [Range(1, 100)] int Limit = 20,
    [ValidIsbn(RequireCanonical = true)] string? Cursor = null
);
