using System.Text.Json.Serialization;

namespace BooksManagement.Api.Auditing;

[JsonConverter(typeof(JsonStringEnumConverter<BookAuditEventType>))]
public enum BookAuditEventType
{
    BookCreated,
    BookUpdated,
    BookDeleted,
}
