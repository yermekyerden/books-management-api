using BooksManagement.Api.Auditing;

namespace BooksManagement.Api.Books;

public sealed class BookService(IBookRepository repository, IAuditPublisher auditPublisher)
    : IBookService
{
    public async Task<bool> CreateAsync(Book book, CancellationToken cancellationToken)
    {
        var created = await repository.CreateAsync(book, cancellationToken);

        if (!created)
        {
            return false;
        }

        await PublishAuditEventAsync(
            BookAuditEventType.BookCreated,
            book.Isbn,
            before: null,
            after: book
        );

        return true;
    }

    public Task<Book?> GetAsync(string isbn, CancellationToken cancellationToken)
    {
        return repository.GetAsync(isbn, cancellationToken);
    }

    public Task<BookPage> ListAsync(int limit, string? cursor, CancellationToken cancellationToken)
    {
        return repository.ListAsync(limit, cursor, cancellationToken);
    }

    public async Task<Book?> UpdateAsync(Book book, CancellationToken cancellationToken)
    {
        var previousBook = await repository.UpdateAsync(book, cancellationToken);

        if (previousBook is null)
        {
            return null;
        }

        await PublishAuditEventAsync(
            BookAuditEventType.BookUpdated,
            book.Isbn,
            before: previousBook,
            after: book
        );

        return book;
    }

    public async Task<bool> DeleteAsync(string isbn, CancellationToken cancellationToken)
    {
        var deletedBook = await repository.DeleteAsync(isbn, cancellationToken);

        if (deletedBook is null)
        {
            return false;
        }

        await PublishAuditEventAsync(
            BookAuditEventType.BookDeleted,
            isbn,
            before: deletedBook,
            after: null
        );

        return true;
    }

    private async Task PublishAuditEventAsync(
        BookAuditEventType eventType,
        string isbn,
        Book? before,
        Book? after
    )
    {
        var occurredAt = DateTimeOffset.UtcNow;

        var auditEvent = new BookAuditEvent(
            Guid.CreateVersion7(occurredAt),
            eventType,
            occurredAt,
            isbn,
            before,
            after
        );

        await auditPublisher.PublishAsync(auditEvent, CancellationToken.None);
    }
}
