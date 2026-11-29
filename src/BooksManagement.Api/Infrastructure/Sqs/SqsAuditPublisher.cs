using System.Text.Json;
using Amazon.SQS;
using Amazon.SQS.Model;
using BooksManagement.Api.Auditing;
using Microsoft.Extensions.Options;

namespace BooksManagement.Api.Infrastructure.Sqs;

public sealed class SqsAuditPublisher(
    IAmazonSQS client,
    IOptions<SqsOptions> options,
    ILogger<SqsAuditPublisher> logger
) : IAuditPublisher
{
    private readonly string _queueUrl = options.Value.QueueUrl;

    public async Task PublishAsync(BookAuditEvent auditEvent, CancellationToken cancellationToken)
    {
        var messageBody = JsonSerializer.Serialize(auditEvent, JsonSerializerOptions.Web);

        var request = new SendMessageRequest { QueueUrl = _queueUrl, MessageBody = messageBody };

        var response = await client.SendMessageAsync(request, cancellationToken);

        logger.LogInformation(
            "Published audit event {EventId} as SQS message {MessageId}",
            auditEvent.EventId,
            response.MessageId
        );
    }
}
