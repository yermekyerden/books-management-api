FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY global.json .
COPY src/BooksManagement.Api/BooksManagement.Api.csproj src/BooksManagement.Api/

RUN dotnet restore src/BooksManagement.Api/BooksManagement.Api.csproj

COPY src/BooksManagement.Api/ src/BooksManagement.Api/

RUN dotnet publish src/BooksManagement.Api/BooksManagement.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

USER $APP_UID

ENTRYPOINT ["dotnet", "BooksManagement.Api.dll"]
