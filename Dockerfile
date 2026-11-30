FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:8c6edfb26c85153f236d26efebd9ad349aec403583f343f201ee67838b23658d AS build

WORKDIR /src

COPY global.json .
COPY src/BooksManagement.Api/BooksManagement.Api.csproj src/BooksManagement.Api/
COPY src/BooksManagement.Api/packages.lock.json src/BooksManagement.Api/

RUN dotnet restore src/BooksManagement.Api/BooksManagement.Api.csproj --locked-mode

COPY src/BooksManagement.Api/ src/BooksManagement.Api/

RUN dotnet publish src/BooksManagement.Api/BooksManagement.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0@sha256:aac50ceef10391e78a899e3d2ccd00bbafa2dcb56ccf4586cbccf00edb84fc21 AS runtime

WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

USER $APP_UID

ENTRYPOINT ["dotnet", "BooksManagement.Api.dll"]
