namespace BooksManagement.Api.Infrastructure.Sqs;

public sealed class SqsOptions
{
    public const string SectionName = "Sqs";

    public string QueueUrl { get; init; } = string.Empty;
}
