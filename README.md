# Books Management API

REST API for the Sunrise Sprint project. It manages books in Amazon DynamoDB
and publishes audit events to Amazon SQS for asynchronous processing.

## Technology

- .NET 10 LTS and ASP.NET Core Controllers
- Amazon DynamoDB, Amazon SQS and AWS SDK for .NET
- OpenAPI
- Docker
- xUnit, NSubstitute, Testcontainers and DynamoDB Local
- CSharpier and Just

## Architecture

```mermaid
flowchart LR
    Client[HTTP client] --> Controller[BooksController]
    Controller --> Service[IBookService]
    Service --> Repository[IBookRepository]
    Service --> Publisher[IAuditPublisher]
    Repository --> DynamoDB[Amazon DynamoDB]
    Publisher --> SQS[Amazon SQS]
```

The API uses a single application project with separated responsibilities:

- `Books/` — application models, service, repository contract and ISBN validation.
- `Auditing/` — audit event models and publisher contract.
- `Contracts/` — HTTP request and response models and validation attributes.
- `Controllers/` — HTTP endpoints and response mapping.
- `Infrastructure/` — DynamoDB and SQS implementations.

The infrastructure is provisioned separately through the
`books-management-infrastructure` repository.

## Prerequisites

- .NET 10 SDK (see `global.json`)
- Just
- Docker (for integration tests and container builds)
- AWS CLI with access to the Sunrise Sprint infrastructure (for live API operations)

## Local development

Restore dependencies and development tools:

```bash
just restore
```

Authenticate with AWS:

```bash
just login
```

The `justfile` defaults to the `sunrise-sprint` AWS profile and the
`ap-southeast-2` region. These defaults can be overridden with environment variables.

Retrieve the audit queue URL from the deployed CloudFormation foundation stack:

```bash
Sqs__QueueUrl="$(aws cloudformation describe-stacks \
    --profile sunrise-sprint \
    --region ap-southeast-2 \
    --stack-name sunrise-sprint-foundation \
    --query "Stacks[0].Outputs[?OutputKey=='AuditQueueUrl'].OutputValue | [0]" \
    --output text)" && export Sqs__QueueUrl
```

Ensure the command succeeds and returns a valid queue URL before starting the API.

Build and run the application:

```bash
just build
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5150 just run
```

The API is available at `http://localhost:5150` with the settings above.
Use `just watch` instead of `just run` for hot reload.

## Configuration

| Configuration key    | Environment variable  | Default                          |
| -------------------- | --------------------- | -------------------------------- |
| `DynamoDb:TableName` | `DynamoDb__TableName` | `sunrise-sprint-books`           |
| `Sqs:QueueUrl`       | `Sqs__QueueUrl`       | None (required)                  |
| AWS region           | `AWS_REGION`          | `ap-southeast-2` when using Just |
| AWS profile          | `AWS_PROFILE`         | `sunrise-sprint` when using Just |

The table name and queue URL are validated at application startup for nonempty values.

## API endpoints

| Method | Endpoint        | Description              | Expected status codes |
| ------ | --------------- | ------------------------ | --------------------- |
| POST   | `/books`        | Create a book            | 201, 400, 409         |
| GET    | `/books`        | List books               | 200, 400              |
| GET    | `/books/{isbn}` | Retrieve a book          | 200, 400, 404         |
| PUT    | `/books/{isbn}` | Update a book            | 200, 400, 404         |
| DELETE | `/books/{isbn}` | Delete a book            | 204, 400, 404         |
| GET    | `/health`       | Application health check | 200                   |

The OpenAPI document is available at `/openapi/v1.json` in the Development
environment.

### Create a book

```http
POST /books
Content-Type: application/json

{
  "isbn": "978-0-13-235088-4",
  "title": "Clean Code",
  "description": "Software craftsmanship"
}
```

A successful creation returns HTTP 201, the created book and a `Location` header
pointing to its canonical resource URL.

Updates accept only `title` and `description`; ISBN cannot be changed.

### Validation

- ISBN-10 and ISBN-13 identifiers are validated using their checksums and normalized
  to ISBN-13 without separators. This does not verify actual ISBN registration.
- Title is required and limited to 200 characters.
- Description is required and limited to 10,000 characters.
- Unknown JSON properties in create and update requests are rejected.
- Book endpoints have a request body size limit of 128 KiB.

### Pagination

```http
GET /books?limit=20
```

The default page size is 20, with an allowed range of 1 to 100.
The response contains `items` and `nextCursor`. Pass the returned cursor
unchanged to retrieve the next page:

```http
GET /books?limit=20&cursor=9780132350884
```

A null cursor indicates the end of pagination. Books are returned in an
unspecified order, and pagination does not provide a snapshot of the table.

### Error handling

Invalid requests return validation problem details. Duplicate ISBNs return
HTTP 409, and operations on missing books return HTTP 404. Unexpected
application failures are handled centrally.

## Audit events

The API publishes JSON audit events to SQS after successful book mutations.

| Event         | Before        | After        |
| ------------- | ------------- | ------------ |
| `BookCreated` | null          | Created book |
| `BookUpdated` | Previous book | Updated book |
| `BookDeleted` | Deleted book  | null         |

Each event includes a UUIDv7 `eventId`, `eventType`, UTC `occurredAt`, `isbn`,
`before`, `after` and `schemaVersion` (currently 1).

Read operations and rejected mutations do not publish audit events.
Successful SQS publication does not confirm downstream processing.

## Testing

```bash
just test-unit
just test-integration
just test
```

Unit tests cover application behavior, ISBN validation, audit serialization and
SQS publishing. Integration tests cover DynamoDB repository operations and HTTP
routing, validation, response contracts and error handling.

DynamoDB integration tests use disposable local Docker containers managed by
Testcontainers. HTTP integration tests use `WebApplicationFactory` with
substituted application dependencies. Neither test suite requires live AWS
resources or credentials.

Docker must be running for the DynamoDB integration tests.

## Docker

Build the application image:

```bash
docker build -t books-management-api:local .
```

Run a local startup smoke test without live AWS configuration:

```bash
docker run --rm \
    --name books-management-api \
    -p 127.0.0.1:8080:8080 \
    -e AWS_REGION=ap-southeast-2 \
    -e Sqs__QueueUrl=https://example.invalid/audit-queue \
    books-management-api:local
```

In another terminal:

```bash
curl --fail http://localhost:8080/health
```

The health endpoint verifies application availability, not DynamoDB or SQS
connectivity. Do not use the placeholder queue URL for book operations.

The multi-stage Dockerfile produces a runtime image containing only the
published API and its dependencies. The application runs as a non-root user.
The image does not contain the .NET SDK or test projects.

## Development commands

| Command                 | Purpose                                      |
| ----------------------- | -------------------------------------------- |
| `just`                  | List available recipes                       |
| `just login`            | Authenticate with AWS                        |
| `just restore`          | Restore dependencies and local tools         |
| `just build`            | Build the solution                           |
| `just run`              | Run the API                                  |
| `just watch`            | Run the API with hot reload                  |
| `just test`             | Run all tests                                |
| `just test-unit`        | Run unit tests                               |
| `just test-integration` | Run integration tests                        |
| `just format`           | Format the codebase                          |
| `just format-check`     | Verify formatting                            |
| `just audit`            | Audit NuGet dependencies for vulnerabilities |
| `just clean`            | Clean build artifacts                        |

## Security

Local development uses temporary AWS credentials. The intended EC2 deployment
uses an IAM instance role rather than stored AWS credentials.

AWS credentials and private keys must never be committed to the repository
or included in container images.

The API does not implement client authentication or authorization. It is intended
for restricted network access, not direct public exposure.

## Known limitations

- DynamoDB mutations and SQS publication are separate operations. If a database
  mutation succeeds but audit publication fails, the mutation remains persisted
  and its audit event may be missing (Dual Write Problem).
- SQS Standard queues can deliver messages more than once or out of order.
  Downstream consumers must handle duplicate deliveries.
- The health endpoint does not check external dependencies.
- The API uses DynamoDB Scan for listing books, which is appropriate for the
  current workload but should be reconsidered as data volume grows.
