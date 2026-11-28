namespace BooksManagement.Api.Books;

/// <summary>
/// Provides persistence operations for books.
/// </summary>
public interface IBookRepository
{
    /// <summary>
    /// Creates a book without replacing an existing book.
    /// </summary>
    /// <returns>
    /// True if the book was created; otherwise, false if its ISBN already exists.
    /// </returns>
    Task<bool> CreateAsync(Book book, CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves a book by its ISBN.
    /// </summary>
    /// <returns>
    /// The requested book, or null if it does not exist.
    /// </returns>
    Task<Book?> GetAsync(string isbn, CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves a page of books in an unspecified order.
    /// </summary>
    /// <param name="limit">The maximum number of items to evaluate.</param>
    /// <param name="cursor">The continuation cursor from the previous page, or null to retrieve the first page.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>
    /// A page of books with an optional continuation cursor.
    /// </returns>
    Task<BookPage> ListAsync(int limit, string? cursor, CancellationToken cancellationToken);

    /// <summary>
    /// Updates an existing book without changing its ISBN.
    /// </summary>
    /// <returns>
    /// The book's state before the update, or null if the book does not exist.
    /// </returns>
    Task<Book?> UpdateAsync(Book book, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes a book by its ISBN.
    /// </summary>
    /// <returns>
    /// The deleted book's state, or null if the book does not exist.
    /// </returns>
    Task<Book?> DeleteAsync(string isbn, CancellationToken cancellationToken);
}
