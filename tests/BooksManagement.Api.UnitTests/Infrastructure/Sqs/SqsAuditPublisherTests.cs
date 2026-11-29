using System.Text.Json;
using Amazon.SQS;
using Amazon.SQS.Model;
using BooksManagement.Api.Auditing;
using BooksManagement.Api.Books;
using BooksManagement.Api.Infrastructure.Sqs;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace BooksManagement.Api.UnitTests.Infrastructure.Sqs;

public sealed class SqsAuditPublisherTests
{
    private const string QueueUrl = "https://example.invalid/audit-queue";

    private readonly IAmazonSQS _client;
    private readonly SqsAuditPublisher _publisher;

    public SqsAuditPublisherTests()
    {
        _client = Substitute.For<IAmazonSQS>();

        var options = Options.Create(new SqsOptions { QueueUrl = QueueUrl });

        _publisher = new SqsAuditPublisher(
            _client,
            options,
            NullLogger<SqsAuditPublisher>.Instance
        );
    }

    [Fact]
    public async Task PublishAsync_SendsSerializedEventToConfiguredQueue()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        var auditEvent = new BookAuditEvent(
            Guid.CreateVersion7(),
            BookAuditEventType.BookCreated,
            DateTimeOffset.UtcNow,
            book.Isbn,
            Before: null,
            After: book
        );

        using var cancellationSource = new CancellationTokenSource();

        var requests = new List<SendMessageRequest>();

        _client
            .SendMessageAsync(
                Arg.Do<SendMessageRequest>(requests.Add),
                Arg.Any<CancellationToken>()
            )
            .Returns(new SendMessageResponse { MessageId = "message-1" });

        await _publisher.PublishAsync(auditEvent, cancellationSource.Token);

        var request = Assert.Single(requests);

        Assert.Equal(QueueUrl, request.QueueUrl);

        using var document = JsonDocument.Parse(request.MessageBody);
        var root = document.RootElement;

        Assert.Equal(auditEvent.EventId, root.GetProperty("eventId").GetGuid());
        Assert.Equal("BookCreated", root.GetProperty("eventType").GetString());
        Assert.Equal(book.Isbn, root.GetProperty("isbn").GetString());
        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());

        await _client
            .Received(1)
            .SendMessageAsync(Arg.Any<SendMessageRequest>(), cancellationSource.Token);
    }

    [Fact]
    public async Task PublishAsync_WhenSqsFails_PropagatesException()
    {
        var book = new Book("9780132350884", "Clean Code", "Software craftsmanship");

        var auditEvent = new BookAuditEvent(
            Guid.CreateVersion7(),
            BookAuditEventType.BookCreated,
            DateTimeOffset.UtcNow,
            book.Isbn,
            Before: null,
            After: book
        );

        var expectedException = new AmazonSQSException("SQS is unavailable");

        _client
            .SendMessageAsync(Arg.Any<SendMessageRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<SendMessageResponse>(expectedException));

        var exception = await Assert.ThrowsAsync<AmazonSQSException>(() =>
            _publisher.PublishAsync(auditEvent, CancellationToken.None)
        );

        Assert.Same(expectedException, exception);
    }
}
