using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace BooksManagement.Api.Contracts.Books;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateBookRequest(
    [Required, StringLength(200)] string Title,
    [Required, StringLength(10000)] string Description
);
