namespace BooksManagement.Api.Books;

public sealed class BookService(IBookRepository repository) : IBookService
{
    public Task<bool> CreateAsync(Book book, CancellationToken cancellationToken)
    {
        return repository.CreateAsync(book, cancellationToken);
    }

    public Task<Book?> GetAsync(string isbn, CancellationToken cancellationToken)
    {
        return repository.GetAsync(isbn, cancellationToken);
    }

    public Task<BookPage> ListAsync(int limit, string? cursor, CancellationToken cancellationToken)
    {
        return repository.ListAsync(limit, cursor, cancellationToken);
    }

    public Task<Book?> UpdateAsync(Book book, CancellationToken cancellationToken)
    {
        return repository.UpdateAsync(book, cancellationToken);
    }

    public Task<bool> DeleteAsync(string isbn, CancellationToken cancellationToken)
    {
        return repository.DeleteAsync(isbn, cancellationToken);
    }
}
