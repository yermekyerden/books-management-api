namespace BooksManagement.Api.Books;

/// <summary>
/// Provides book management operations and publishes audit events for successful mutations.
/// </summary>
public interface IBookService
{
    /// <summary>
    /// Creates a book and publishes a creation audit event.
    /// </summary>
    /// <returns>
    /// True if created; otherwise, false if the ISBN already exists.
    /// </returns>
    Task<bool> CreateAsync(Book book, CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves a book by its ISBN.
    /// </summary>
    /// <returns>
    /// The book, or null if it does not exist.
    /// </returns>
    Task<Book?> GetAsync(string isbn, CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves a page of books using an optional continuation cursor.
    /// </summary>
    Task<BookPage> ListAsync(int limit, string? cursor, CancellationToken cancellationToken);

    /// <summary>
    /// Updates an existing book and publishes an update audit event.
    /// </summary>
    /// <returns>
    /// The updated book, or null if it does not exist.
    /// </returns>
    Task<Book?> UpdateAsync(Book book, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes a book and publishes a deletion audit event.
    /// </summary>
    /// <returns>
    /// True if deleted; otherwise, false if it does not exist.
    /// </returns>
    Task<bool> DeleteAsync(string isbn, CancellationToken cancellationToken);
}
