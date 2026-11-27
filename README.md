# Books Management API

REST API for the Sunrise Sprint project.

## Technology

- .NET 10 LTS
- ASP.NET Core Controllers
- Amazon DynamoDB
- Amazon SQS
- AWS SDK for .NET
- CSharpier
- Just

## Local development

Authenticate with AWS:

    aws login --profile sunrise-sprint --region ap-southeast-2

Restore dependencies and development tools:

    just restore

Build and run the application:

    just build
    just run

## Endpoints

| Method | Path             | Description                              |
| ------ | ---------------- | ---------------------------------------- |
| GET    | /health          | Application availability                 |
| GET    | /openapi/v1.json | OpenAPI specification (Development only) |

## Security

Local development uses temporary AWS credentials.
Deployed applications use an EC2 IAM instance role.

AWS credentials must never be committed to the repository.
