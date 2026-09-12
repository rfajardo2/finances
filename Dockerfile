FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY backend/Finances.Api/Finances.Api.csproj backend/Finances.Api/
COPY backend/Finances.Application/Finances.Application.csproj backend/Finances.Application/
COPY backend/Finances.Domain/Finances.Domain.csproj backend/Finances.Domain/
COPY backend/Finances.Infrastructure/Finances.Infrastructure.csproj backend/Finances.Infrastructure/
RUN dotnet restore backend/Finances.Api/Finances.Api.csproj

COPY backend/ backend/
RUN dotnet publish backend/Finances.Api/Finances.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} dotnet Finances.Api.dll"]
