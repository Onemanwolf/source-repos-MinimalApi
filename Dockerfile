# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj files and restore
COPY ["src/CustomerManagement.API/CustomerManagement.API.csproj", "CustomerManagement.API/"]
COPY ["src/CustomerManagement.Application/CustomerManagement.Application.csproj", "CustomerManagement.Application/"]
COPY ["src/CustomerManagement.Domain/CustomerManagement.Domain.csproj", "CustomerManagement.Domain/"]
COPY ["src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj", "CustomerManagement.Infrastructure/"]

RUN dotnet restore "CustomerManagement.API/CustomerManagement.API.csproj"

# Copy everything else and build
COPY src/ .
WORKDIR "/src/CustomerManagement.API"
RUN dotnet build "CustomerManagement.API.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "CustomerManagement.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Create non-root user
RUN addgroup --system --gid 1000 appgroup \
    && adduser --system --uid 1000 --ingroup appgroup --shell /bin/sh appuser

# Copy published app
COPY --from=publish /app/publish .

# Set ownership
RUN chown -R appuser:appgroup /app

# Switch to non-root user
USER appuser

# Expose port
EXPOSE 8080

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Docker

ENTRYPOINT ["dotnet", "CustomerManagement.API.dll"]
