namespace BooksManagement.Api.Auditing;

/// <summary>
/// Publishes book audit events for asynchronous processing.
/// </summary>
public interface IAuditPublisher
{
    /// <summary>
    /// Publishes an audit event to the messaging infrastructure.
    /// Completion confirms publication, not downstream processing.
    /// </summary>
    Task PublishAsync(BookAuditEvent auditEvent, CancellationToken cancellationToken);
}
