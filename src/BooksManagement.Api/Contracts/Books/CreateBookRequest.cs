using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using BooksManagement.Api.Contracts.Validation;

namespace BooksManagement.Api.Contracts.Books;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CreateBookRequest(
    [Required, ValidIsbn] string Isbn,
    [Required, StringLength(200)] string Title,
    [Required, StringLength(10000)] string Description
);
