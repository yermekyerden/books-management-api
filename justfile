export AWS_PROFILE := env_var_or_default("AWS_PROFILE", "sunrise-sprint")
export AWS_REGION := env_var_or_default("AWS_REGION", "ap-southeast-2")
export AWS_PAGER := ""

project := "src/BooksManagement.Api/BooksManagement.Api.csproj"

default:
    @just --list

# Restore dependencies and local tools
restore:
    dotnet restore
    dotnet tool restore

# Build the solution
build:
    dotnet build

# Run the API
run:
    dotnet run --project {{ project }}

# Run the API with hot reload
watch:
    dotnet watch --project {{ project }} run

# Run automated tests
test:
    dotnet test

# Run unit tests
test-unit:
    dotnet test tests/BooksManagement.Api.UnitTests

# Run integration tests
test-integration:
    dotnet test tests/BooksManagement.Api.IntegrationTests

# Format the codebase
format:
    dotnet csharpier format .

# Verify code formatting
format-check:
    dotnet csharpier check .

# Audit NuGet dependencies
audit:
    dotnet list package --vulnerable --include-transitive

# Clean build artifacts
clean:
    dotnet clean

# Authenticate with AWS
login:
    aws login

# Verify the solution using locked dependencies
check:
    dotnet restore --locked-mode
    dotnet csharpier check .
    dotnet build --no-restore
    dotnet test --no-build

# Build a local container image
image:
    docker build --tag books-management-api:local .
