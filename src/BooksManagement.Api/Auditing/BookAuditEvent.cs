using BooksManagement.Api.Books;

namespace BooksManagement.Api.Auditing;

public sealed record BookAuditEvent(
    Guid EventId,
    BookAuditEventType EventType,
    DateTimeOffset OccurredAt,
    string Isbn,
    Book? Before,
    Book? After
)
{
    public int SchemaVersion { get; } = 1;
}
