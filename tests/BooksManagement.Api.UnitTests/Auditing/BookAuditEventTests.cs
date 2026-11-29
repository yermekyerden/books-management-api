using System.Text.Json;
using BooksManagement.Api.Auditing;
using BooksManagement.Api.Books;

namespace BooksManagement.Api.UnitTests.Auditing;

public sealed class BookAuditEventTests
{
    [Fact]
    public void Serialize_WhenBookCreated_ContainsCreatedBookAndNullBeforeState()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        var occurredAt = new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

        var auditEvent = new BookAuditEvent(
            Guid.CreateVersion7(occurredAt),
            BookAuditEventType.BookCreated,
            occurredAt,
            book.Isbn,
            Before: null,
            After: book
        );

        var json = JsonSerializer.Serialize(auditEvent, JsonSerializerOptions.Web);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Equal(auditEvent.EventId, root.GetProperty("eventId").GetGuid());
        Assert.Equal("BookCreated", root.GetProperty("eventType").GetString());
        Assert.Equal(occurredAt, root.GetProperty("occurredAt").GetDateTimeOffset());
        Assert.Equal(book.Isbn, root.GetProperty("isbn").GetString());
        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("before").ValueKind);

        var after = root.GetProperty("after");

        Assert.Equal(book.Isbn, after.GetProperty("isbn").GetString());
        Assert.Equal(book.Title, after.GetProperty("title").GetString());
        Assert.Equal(book.Description, after.GetProperty("description").GetString());
    }

    [Fact]
    public void Serialize_WhenBookUpdated_ContainsBeforeAndAfterStates()
    {
        var previousBook = new Book("9780132350884", "Original title", "Original description");

        var updatedBook = previousBook with
        {
            Title = "Updated title",
            Description = "Updated description",
        };

        var auditEvent = new BookAuditEvent(
            Guid.CreateVersion7(),
            BookAuditEventType.BookUpdated,
            DateTimeOffset.UtcNow,
            updatedBook.Isbn,
            Before: previousBook,
            After: updatedBook
        );

        var json = JsonSerializer.Serialize(auditEvent, JsonSerializerOptions.Web);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Equal("BookUpdated", root.GetProperty("eventType").GetString());
        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());

        var before = root.GetProperty("before");
        var after = root.GetProperty("after");

        Assert.Equal(previousBook.Isbn, before.GetProperty("isbn").GetString());
        Assert.Equal(previousBook.Title, before.GetProperty("title").GetString());
        Assert.Equal(previousBook.Description, before.GetProperty("description").GetString());

        Assert.Equal(updatedBook.Isbn, after.GetProperty("isbn").GetString());
        Assert.Equal(updatedBook.Title, after.GetProperty("title").GetString());
        Assert.Equal(updatedBook.Description, after.GetProperty("description").GetString());
    }

    [Fact]
    public void Serialize_WhenBookDeleted_ContainsDeletedBookAndNullAfterState()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        var auditEvent = new BookAuditEvent(
            Guid.CreateVersion7(),
            BookAuditEventType.BookDeleted,
            DateTimeOffset.UtcNow,
            book.Isbn,
            Before: book,
            After: null
        );

        var json = JsonSerializer.Serialize(auditEvent, JsonSerializerOptions.Web);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Equal("BookDeleted", root.GetProperty("eventType").GetString());
        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("after").ValueKind);

        var before = root.GetProperty("before");

        Assert.Equal(book.Isbn, before.GetProperty("isbn").GetString());
        Assert.Equal(book.Title, before.GetProperty("title").GetString());
        Assert.Equal(book.Description, before.GetProperty("description").GetString());
    }
}
