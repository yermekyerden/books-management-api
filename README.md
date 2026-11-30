# Books Management API

REST API for Sunrise Sprint. Manages books in Amazon DynamoDB using
ASP.NET Core and .NET 10.

## Architecture

```mermaid
flowchart LR
    Client --> Controller[BooksController]
    Controller --> Service[IBookService]
    Service --> Repository[IBookRepository]
    Repository --> DynamoDB
    DynamoDB --> Streams[DynamoDB Streams]
    Streams --> Audit[Asynchronous audit processing]
```

The API uses a single application project with separated responsibilities:

- Books: application models, services, repository contracts and ISBN validation.
- Contracts: HTTP request and response models and validation.
- Controllers: HTTP routing and response mapping.
- Infrastructure: DynamoDB repository implementation.

Audit processing is external to the API and is implemented in the
books-management-audit repository.

## Development

Requirements: .NET 10 SDK, Just, Docker and AWS CLI.

    just restore
    just check
    just login
    ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5150 just run

The OpenAPI document is available at /openapi/v1.json in Development.

Use `just watch` for hot reload.

## Configuration

| Variable              | Default                        |
| --------------------- | ------------------------------ |
| DynamoDb\_\_TableName | sunrise-sprint-books           |
| AWS_REGION            | ap-southeast-2 when using Just |
| AWS_PROFILE           | sunrise-sprint when using Just |

Local development uses temporary AWS credentials. EC2 uses its IAM
instance role.

## Endpoints

| Method | Endpoint      | Expected status codes |
| ------ | ------------- | --------------------- |
| POST   | /books        | 201, 400, 409         |
| GET    | /books        | 200, 400              |
| GET    | /books/{isbn} | 200, 400, 404         |
| PUT    | /books/{isbn} | 200, 400, 404         |
| DELETE | /books/{isbn} | 204, 400, 404         |
| GET    | /health       | 200                   |

Example creation request:

```json
{
  "isbn": "9780132350884",
  "title": "Clean Code",
  "description": "Software craftsmanship"
}
```

Updates accept title and description. ISBN cannot be changed.

## Validation and pagination

- ISBN-10 and ISBN-13 checksums are validated and normalized to ISBN-13.
- Title is required and limited to 200 characters.
- Description is required and limited to 10,000 characters.
- Unknown JSON properties are rejected.
- Book endpoints enforce a 128 KiB request body limit.

List books with `GET /books?limit=20`. Page size ranges from 1 to 100.
Pass the returned `nextCursor` as the cursor query parameter.

Results have unspecified order and do not represent a consistent
snapshot across pages.

## Testing

    just test-unit
    just test-integration
    just check

Unit tests verify ISBN behavior. Integration tests verify HTTP contracts
and DynamoDB persistence using WebApplicationFactory, NSubstitute,
Testcontainers and DynamoDB Local.

Automated tests do not require live AWS resources.

## Container and deployment

    just image

The multi-stage Dockerfile builds a non-root ASP.NET Core runtime image.
Base images are digest-pinned, and standard NuGet restores use lock files.

GitHub Actions builds and tests the application, publishes an immutable
image to ECR and discovers the current EC2 instance through CloudFormation.

Deployment uses Systems Manager. The previous container is retained for
rollback, and application startup is verified through the health endpoint.

The API listens on EC2 loopback port 8080. Access it through the
infrastructure repository's SSM tunnel recipe.

## Audit processing

DynamoDB Streams captures actual persisted changes. Separate Lambda
functions publish the resulting audit events to SQS and store them in S3.

The API no longer performs a separate audit publication operation.

## Security and limitations

The application is intended for restricted access through Systems Manager.
It does not provide application-level authentication or authorization.

The health endpoint checks application availability, not DynamoDB readiness.

Listing books uses DynamoDB Scan. This is adequate for the current workload
but may require a different access pattern as data volume increases.

Deployment targets a single EC2 instance and is not zero-downtime.
Audit delivery is asynchronous and subject to downstream recovery limits.
