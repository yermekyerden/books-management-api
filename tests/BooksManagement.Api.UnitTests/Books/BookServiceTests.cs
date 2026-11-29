using BooksManagement.Api.Auditing;
using BooksManagement.Api.Books;
using NSubstitute;

namespace BooksManagement.Api.UnitTests.Books;

public sealed class BookServiceTests
{
    private readonly IBookRepository _repository;
    private readonly IAuditPublisher _auditPublisher;
    private readonly BookService _service;

    public BookServiceTests()
    {
        _repository = Substitute.For<IBookRepository>();
        _auditPublisher = Substitute.For<IAuditPublisher>();
        _service = new BookService(_repository, _auditPublisher);
    }

    [Fact]
    public async Task CreateAsync_WhenBookDoesNotExist_CreatesBookAndPublishesAuditEvent()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        var publishedEvents = new List<BookAuditEvent>();

        _repository.CreateAsync(book, CancellationToken.None).Returns(true);

        _auditPublisher
            .PublishAsync(Arg.Do<BookAuditEvent>(publishedEvents.Add), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var result = await _service.CreateAsync(book, CancellationToken.None);

        Assert.True(result);

        var auditEvent = Assert.Single(publishedEvents);

        Assert.Equal(BookAuditEventType.BookCreated, auditEvent.EventType);
        Assert.Equal(book.Isbn, auditEvent.Isbn);
        Assert.Equal(7, auditEvent.EventId.Version);
        Assert.Null(auditEvent.Before);
        Assert.Equal(book, auditEvent.After);
    }

    [Fact]
    public async Task CreateAsync_WhenBookAlreadyExists_ReturnsFalseWithoutPublishing()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        _repository.CreateAsync(book, CancellationToken.None).Returns(false);

        var result = await _service.CreateAsync(book, CancellationToken.None);

        Assert.False(result);

        await _auditPublisher
            .DidNotReceive()
            .PublishAsync(Arg.Any<BookAuditEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetAsync_WhenBookExists_ReturnsBook()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        _repository.GetAsync(book.Isbn, CancellationToken.None).Returns(book);

        var result = await _service.GetAsync(book.Isbn, CancellationToken.None);

        Assert.Equal(book, result);

        await _auditPublisher
            .DidNotReceive()
            .PublishAsync(Arg.Any<BookAuditEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetAsync_WhenBookDoesNotExist_ReturnsNull()
    {
        var isbn = "9780132350884";

        _repository.GetAsync(isbn, CancellationToken.None).Returns((Book?)null);

        var result = await _service.GetAsync(isbn, CancellationToken.None);

        Assert.Null(result);

        await _auditPublisher
            .DidNotReceive()
            .PublishAsync(Arg.Any<BookAuditEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ListAsync_ReturnsBooksAndContinuationCursor()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        var limit = 1;
        var cursor = "9780201616224";
        var page = new BookPage([book], book.Isbn);

        _repository.ListAsync(limit, cursor, CancellationToken.None).Returns(page);

        var result = await _service.ListAsync(limit, cursor, CancellationToken.None);

        Assert.Equal(book, Assert.Single(result.Items));
        Assert.Equal(book.Isbn, result.NextCursor);

        await _auditPublisher
            .DidNotReceive()
            .PublishAsync(Arg.Any<BookAuditEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_WhenBookExists_UpdatesBookAndPublishesAuditEvent()
    {
        var previousBook = new Book("9780132350884", "Original title", "Original description");

        var updatedBook = previousBook with
        {
            Title = "Updated title",
            Description = "Updated description",
        };

        var publishedEvents = new List<BookAuditEvent>();

        _repository.UpdateAsync(updatedBook, CancellationToken.None).Returns(previousBook);

        _auditPublisher
            .PublishAsync(Arg.Do<BookAuditEvent>(publishedEvents.Add), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var result = await _service.UpdateAsync(updatedBook, CancellationToken.None);

        Assert.Equal(updatedBook, result);

        var auditEvent = Assert.Single(publishedEvents);

        Assert.Equal(BookAuditEventType.BookUpdated, auditEvent.EventType);
        Assert.Equal(updatedBook.Isbn, auditEvent.Isbn);
        Assert.Equal(previousBook, auditEvent.Before);
        Assert.Equal(updatedBook, auditEvent.After);
    }

    [Fact]
    public async Task UpdateAsync_WhenBookDoesNotExist_ReturnsNullWithoutPublishing()
    {
        var book = new Book("9780132350884", "Updated title", "Updated description");

        _repository.UpdateAsync(book, CancellationToken.None).Returns((Book?)null);

        var result = await _service.UpdateAsync(book, CancellationToken.None);

        Assert.Null(result);

        await _auditPublisher
            .DidNotReceive()
            .PublishAsync(Arg.Any<BookAuditEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_WhenBookExists_DeletesBookAndPublishesAuditEvent()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        var publishedEvents = new List<BookAuditEvent>();

        _repository.DeleteAsync(book.Isbn, CancellationToken.None).Returns(book);

        _auditPublisher
            .PublishAsync(Arg.Do<BookAuditEvent>(publishedEvents.Add), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var result = await _service.DeleteAsync(book.Isbn, CancellationToken.None);

        Assert.True(result);

        var auditEvent = Assert.Single(publishedEvents);

        Assert.Equal(BookAuditEventType.BookDeleted, auditEvent.EventType);
        Assert.Equal(book.Isbn, auditEvent.Isbn);
        Assert.Equal(book, auditEvent.Before);
        Assert.Null(auditEvent.After);
    }

    [Fact]
    public async Task DeleteAsync_WhenBookDoesNotExist_ReturnsFalseWithoutPublishing()
    {
        var isbn = "9780132350884";

        _repository.DeleteAsync(isbn, CancellationToken.None).Returns((Book?)null);

        var result = await _service.DeleteAsync(isbn, CancellationToken.None);

        Assert.False(result);

        await _auditPublisher
            .DidNotReceive()
            .PublishAsync(Arg.Any<BookAuditEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_WhenRepositoryFails_DoesNotPublishAuditEvent()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        var expectedException = new InvalidOperationException("Repository failure");

        _repository
            .CreateAsync(book, CancellationToken.None)
            .Returns(Task.FromException<bool>(expectedException));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.CreateAsync(book, CancellationToken.None)
        );

        Assert.Same(expectedException, exception);

        await _auditPublisher
            .DidNotReceive()
            .PublishAsync(Arg.Any<BookAuditEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_WhenAuditPublisherFails_PropagatesException()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        var expectedException = new InvalidOperationException("Publisher failure");

        _repository.CreateAsync(book, CancellationToken.None).Returns(true);

        _auditPublisher
            .PublishAsync(Arg.Any<BookAuditEvent>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(expectedException));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.CreateAsync(book, CancellationToken.None)
        );

        Assert.Same(expectedException, exception);
    }

    [Fact]
    public async Task CreateAsync_WhenCancelledAfterMutation_StillPublishesAuditEvent()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        using var cancellationSource = new CancellationTokenSource();

        _repository
            .CreateAsync(book, cancellationSource.Token)
            .Returns(_ =>
            {
                cancellationSource.Cancel();
                return true;
            });

        var result = await _service.CreateAsync(book, cancellationSource.Token);

        Assert.True(result);
        Assert.True(cancellationSource.IsCancellationRequested);

        await _auditPublisher
            .Received(1)
            .PublishAsync(Arg.Any<BookAuditEvent>(), Arg.Any<CancellationToken>());

        await _auditPublisher
            .Received(1)
            .PublishAsync(Arg.Any<BookAuditEvent>(), CancellationToken.None);
    }
}
