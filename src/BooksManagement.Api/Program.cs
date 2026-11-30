using Amazon.DynamoDBv2;
using BooksManagement.Api.Books;
using BooksManagement.Api.Infrastructure.DynamoDb;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddProblemDetails();

builder.Services.AddDefaultAWSOptions(builder.Configuration.GetAWSOptions());

builder.Services.AddAWSService<IAmazonDynamoDB>();

builder
    .Services.AddOptions<DynamoDbOptions>()
    .BindConfiguration(DynamoDbOptions.SectionName)
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.TableName),
        failureMessage: "DynamoDB table name must be configured."
    )
    .ValidateOnStart();

builder.Services.AddSingleton<IBookRepository, DynamoDbBookRepository>();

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
