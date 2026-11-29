using Amazon.DynamoDBv2;
using Amazon.SQS;
using BooksManagement.Api.Auditing;
using BooksManagement.Api.Books;
using BooksManagement.Api.Infrastructure.DynamoDb;
using BooksManagement.Api.Infrastructure.Sqs;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddProblemDetails();

builder.Services.AddDefaultAWSOptions(builder.Configuration.GetAWSOptions());

builder.Services.AddAWSService<IAmazonDynamoDB>();
builder.Services.AddAWSService<IAmazonSQS>();

builder
    .Services.AddOptions<DynamoDbOptions>()
    .BindConfiguration(DynamoDbOptions.SectionName)
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.TableName),
        failureMessage: "DynamoDB table name must be configured."
    )
    .ValidateOnStart();

builder
    .Services.AddOptions<SqsOptions>()
    .BindConfiguration(SqsOptions.SectionName)
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.QueueUrl),
        failureMessage: "SQS queue URL must be configured."
    )
    .ValidateOnStart();

builder.Services.AddSingleton<IBookRepository, DynamoDbBookRepository>();
builder.Services.AddSingleton<IAuditPublisher, SqsAuditPublisher>();

builder.Services.AddScoped<IBookService, BookService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();
app.MapHealthChecks("/health");
app.MapControllers();

await app.RunAsync();
