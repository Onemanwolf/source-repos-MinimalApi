# Agent 6: Docker Configuration & Orchestration

## ⚠️ MANDATORY: Read Standards First

**Before starting this agent, you MUST read and understand:**
📋 **[MASTER-STANDARDS.md](./MASTER-STANDARDS.md)** - Clean Architecture, DDD, and .NET coding standards

Key relevant sections for this agent:
- Security standards (secrets management, environment variables)
- Configuration management best practices
- .NET coding standards for configuration

**All code must comply with these standards.** Violations will be caught in Agent 7 (Quality Control).

---

## Objective
Create Docker configuration to containerize the Customer Management API and orchestrate all services (API, MongoDB, Kafka, Zookeeper) using docker-compose. This enables the entire solution to run with a single command.

## Context
Docker containerization provides:
- **Consistency**: Same environment across development, testing, and production
- **Isolation**: Each service runs in its own container
- **Orchestration**: docker-compose manages multi-container applications
- **Portability**: Run anywhere Docker is installed

## Dependencies
**Requires Agent 5 Complete**: Needs the API project with proper configuration files.

## Detailed Tasks

### Step 1: Create Dockerfile for API

**File**: `src/CustomerManagement.API/Dockerfile`
```dockerfile
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution file
COPY ["CustomerManagement.sln", "./"]

# Copy project files
COPY ["src/CustomerManagement.Domain/CustomerManagement.Domain.csproj", "src/CustomerManagement.Domain/"]
COPY ["src/CustomerManagement.Application/CustomerManagement.Application.csproj", "src/CustomerManagement.Application/"]
COPY ["src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj", "src/CustomerManagement.Infrastructure/"]
COPY ["src/CustomerManagement.API/CustomerManagement.API.csproj", "src/CustomerManagement.API/"]

# Restore dependencies
RUN dotnet restore "src/CustomerManagement.API/CustomerManagement.API.csproj"

# Copy all source code
COPY . .

# Build the application
WORKDIR "/src/src/CustomerManagement.API"
RUN dotnet build "CustomerManagement.API.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "CustomerManagement.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Create non-root user for security
RUN addgroup --system --gid 1001 appuser && \
    adduser --system --uid 1001 --ingroup appuser appuser

# Copy published files
COPY --from=publish /app/publish .

# Change ownership
RUN chown -R appuser:appuser /app

# Switch to non-root user
USER appuser

# Expose port
EXPOSE 8080

# Set environment
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Docker

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
  CMD curl -f http://localhost:8080/health || exit 1

# Run the application
ENTRYPOINT ["dotnet", "CustomerManagement.API.dll"]
```

### Step 2: Create .dockerignore File

**File**: `.dockerignore`
```
# Build results
**/bin/
**/obj/
**/out/

# Visual Studio
.vs/
*.user
*.suo
*.userosscache
*.sln.docstates

# Rider
.idea/
*.sln.iml

# VS Code
.vscode/

# Test results
TestResults/
*.trx

# NuGet
*.nupkg
*.snupkg
**/packages/

# Docker
**/Dockerfile
**/docker-compose*
**/.dockerignore

# Git
.git/
.gitignore
.gitattributes

# Documentation
**/*.md
!README.md

# OS files
.DS_Store
Thumbs.db

# Temporary files
*.tmp
*.temp
*.log

# Agent instructions
.agents/
```

### Step 3: Create docker-compose.yml

**File**: `docker-compose.yml`
```yaml
version: '3.8'

services:
  # Zookeeper - Required for Kafka
  zookeeper:
    image: confluentinc/cp-zookeeper:7.5.0
    container_name: customer-management-zookeeper
    environment:
      ZOOKEEPER_CLIENT_PORT: 2181
      ZOOKEEPER_TICK_TIME: 2000
    ports:
      - "2181:2181"
    networks:
      - customer-network
    healthcheck:
      test: ["CMD", "nc", "-z", "localhost", "2181"]
      interval: 10s
      timeout: 5s
      retries: 5

  # Kafka - Message Broker
  kafka:
    image: confluentinc/cp-kafka:7.5.0
    container_name: customer-management-kafka
    depends_on:
      zookeeper:
        condition: service_healthy
    ports:
      - "9092:9092"
      - "29092:29092"
    environment:
      KAFKA_BROKER_ID: 1
      KAFKA_ZOOKEEPER_CONNECT: zookeeper:2181
      KAFKA_ADVERTISED_LISTENERS: PLAINTEXT://kafka:9092,PLAINTEXT_HOST://localhost:29092
      KAFKA_LISTENER_SECURITY_PROTOCOL_MAP: PLAINTEXT:PLAINTEXT,PLAINTEXT_HOST:PLAINTEXT
      KAFKA_INTER_BROKER_LISTENER_NAME: PLAINTEXT
      KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR: 1
      KAFKA_AUTO_CREATE_TOPICS_ENABLE: 'true'
      KAFKA_LOG_RETENTION_HOURS: 168
      KAFKA_LOG_SEGMENT_BYTES: 1073741824
    networks:
      - customer-network
    healthcheck:
      test: ["CMD", "kafka-broker-api-versions", "--bootstrap-server", "localhost:9092"]
      interval: 10s
      timeout: 10s
      retries: 10
      start_period: 30s

  # MongoDB - Database
  mongodb:
    image: mongo:7.0
    container_name: customer-management-mongodb
    ports:
      - "27017:27017"
    environment:
      MONGO_INITDB_DATABASE: CustomerManagementDb
    volumes:
      - mongodb-data:/data/db
      - mongodb-config:/data/configdb
    networks:
      - customer-network
    healthcheck:
      test: ["CMD", "mongosh", "--eval", "db.adminCommand('ping')"]
      interval: 10s
      timeout: 5s
      retries: 5
      start_period: 10s

  # Customer Management API
  api:
    build:
      context: .
      dockerfile: src/CustomerManagement.API/Dockerfile
    container_name: customer-management-api
    depends_on:
      mongodb:
        condition: service_healthy
      kafka:
        condition: service_healthy
    ports:
      - "8080:8080"
    environment:
      - ASPNETCORE_ENVIRONMENT=Docker
      - ASPNETCORE_URLS=http://+:8080
    networks:
      - customer-network
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:8080/health"]
      interval: 30s
      timeout: 10s
      retries: 3
      start_period: 40s
    restart: unless-stopped

  # Kafka UI (Optional - for monitoring Kafka topics)
  kafka-ui:
    image: provectuslabs/kafka-ui:latest
    container_name: customer-management-kafka-ui
    depends_on:
      kafka:
        condition: service_healthy
    ports:
      - "8081:8080"
    environment:
      KAFKA_CLUSTERS_0_NAME: local
      KAFKA_CLUSTERS_0_BOOTSTRAPSERVERS: kafka:9092
      KAFKA_CLUSTERS_0_ZOOKEEPER: zookeeper:2181
    networks:
      - customer-network

networks:
  customer-network:
    driver: bridge
    name: customer-management-network

volumes:
  mongodb-data:
    name: customer-management-mongodb-data
  mongodb-config:
    name: customer-management-mongodb-config
```

### Step 4: Create docker-compose.override.yml (for development)

**File**: `docker-compose.override.yml`
```yaml
version: '3.8'

services:
  api:
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - Logging__LogLevel__Default=Debug
    volumes:
      # Enable live code updates during development
      - ./src/CustomerManagement.API:/app:ro
```

### Step 5: Create Startup Scripts

**File**: `scripts/start.sh`
```bash
#!/bin/bash

echo "========================================="
echo "Customer Management API - Starting"
echo "========================================="

# Check if Docker is running
if ! docker info > /dev/null 2>&1; then
    echo "Error: Docker is not running. Please start Docker and try again."
    exit 1
fi

# Build and start all services
echo "Building and starting services..."
docker-compose up --build -d

# Wait for services to be healthy
echo ""
echo "Waiting for services to be healthy..."
sleep 10

# Check service health
echo ""
echo "Checking service health..."
docker-compose ps

echo ""
echo "========================================="
echo "Services are starting up!"
echo "========================================="
echo ""
echo "API Swagger UI:    http://localhost:8080/swagger"
echo "API Health Check:  http://localhost:8080/health"
echo "Kafka UI:          http://localhost:8081"
echo "MongoDB:           mongodb://localhost:27017"
echo ""
echo "To view logs: docker-compose logs -f"
echo "To stop:      docker-compose down"
echo "========================================="
```

**File**: `scripts/stop.sh`
```bash
#!/bin/bash

echo "========================================="
echo "Customer Management API - Stopping"
echo "========================================="

docker-compose down

echo "All services stopped."
```

**File**: `scripts/clean.sh`
```bash
#!/bin/bash

echo "========================================="
echo "Customer Management API - Cleaning"
echo "========================================="

# Stop all containers
docker-compose down

# Remove volumes (will delete all data)
docker-compose down -v

# Remove images
docker-compose down --rmi all

echo "All services, volumes, and images removed."
```

Make scripts executable:
```bash
chmod +x scripts/start.sh
chmod +x scripts/stop.sh
chmod +x scripts/clean.sh
```

### Step 6: Create README for Docker Setup

**File**: `DOCKER.md`
```markdown
# Docker Setup Guide

## Prerequisites

- Docker Desktop installed and running
- Docker Compose v2.0 or higher
- At least 4GB of RAM allocated to Docker

## Quick Start

### Option 1: Using Scripts (Recommended)

```bash
# Start all services
./scripts/start.sh

# View logs
docker-compose logs -f

# Stop all services
./scripts/stop.sh

# Clean everything (including data)
./scripts/clean.sh
```

### Option 2: Using Docker Compose Commands

```bash
# Build and start all services
docker-compose up --build -d

# View logs
docker-compose logs -f

# Stop services
docker-compose down

# Stop and remove volumes
docker-compose down -v
```

## Services

| Service | Port | URL |
|---------|------|-----|
| API | 8080 | http://localhost:8080/swagger |
| MongoDB | 27017 | mongodb://localhost:27017 |
| Kafka | 9092 | kafka://localhost:9092 |
| Kafka UI | 8081 | http://localhost:8081 |
| Zookeeper | 2181 | localhost:2181 |

## Health Checks

All services include health checks:

```bash
# Check API health
curl http://localhost:8080/health

# Check all services status
docker-compose ps
```

## Useful Commands

```bash
# View API logs
docker-compose logs -f api

# View Kafka logs
docker-compose logs -f kafka

# View MongoDB logs
docker-compose logs -f mongodb

# Restart a specific service
docker-compose restart api

# Execute commands in MongoDB
docker-compose exec mongodb mongosh

# Execute commands in API container
docker-compose exec api sh
```

## Troubleshooting

### Services won't start

1. Check Docker is running: `docker info`
2. Check ports are not in use: `lsof -i :8080 -i :27017 -i :9092`
3. View logs: `docker-compose logs`

### API can't connect to MongoDB

- Check MongoDB is healthy: `docker-compose ps`
- Verify network: `docker network ls`
- Check connection string in appsettings.Docker.json

### API can't connect to Kafka

- Kafka takes longer to start (30-60 seconds)
- Check Kafka is healthy: `docker-compose ps`
- View Kafka logs: `docker-compose logs kafka`

### Reset everything

```bash
# Stop and remove everything
docker-compose down -v --rmi all

# Rebuild from scratch
docker-compose up --build -d
```

## Data Persistence

- MongoDB data is persisted in Docker volumes
- To clear data: `docker-compose down -v`
- Volumes:
  - `customer-management-mongodb-data`
  - `customer-management-mongodb-config`

## Development

To enable live reload during development:

```bash
# Use override file
docker-compose -f docker-compose.yml -f docker-compose.override.yml up
```

## Production Considerations

For production deployment:

1. Use environment variables for sensitive configuration
2. Set up proper logging (ELK, Splunk, etc.)
3. Configure resource limits
4. Use Docker Swarm or Kubernetes for orchestration
5. Set up monitoring (Prometheus, Grafana)
6. Enable HTTPS/TLS
7. Configure backup strategies for MongoDB
```

## Technical Requirements

1. **Docker Engine**: 20.10 or higher
2. **Docker Compose**: 2.0 or higher
3. **Images**:
   - mcr.microsoft.com/dotnet/sdk:8.0
   - mcr.microsoft.com/dotnet/aspnet:8.0
   - mongo:7.0
   - confluentinc/cp-kafka:7.5.0
   - confluentinc/cp-zookeeper:7.5.0
4. **Resource Requirements**:
   - Minimum 4GB RAM
   - Minimum 10GB disk space

## Acceptance Criteria

- [ ] Dockerfile created for API with multi-stage build
- [ ] .dockerignore file excludes unnecessary files
- [ ] docker-compose.yml with all services:
  - API
  - MongoDB
  - Kafka
  - Zookeeper
  - Kafka UI (optional)
- [ ] docker-compose.override.yml for development
- [ ] All services have health checks defined
- [ ] Proper service dependencies (depends_on with conditions)
- [ ] Docker network configured for service communication
- [ ] MongoDB volume for data persistence
- [ ] API uses appsettings.Docker.json for configuration
- [ ] Startup scripts (start.sh, stop.sh, clean.sh)
- [ ] DOCKER.md documentation created
- [ ] API accessible at http://localhost:8080/swagger
- [ ] Swagger UI loads correctly
- [ ] All services can communicate with each other
- [ ] Services restart properly after failure

## Testing Instructions

```bash
# Create scripts directory
mkdir -p scripts

# Make scripts executable
chmod +x scripts/*.sh

# Start all services
./scripts/start.sh

# Wait 30-60 seconds for all services to be healthy

# Check services are running
docker-compose ps

# All services should show "healthy" status

# Test API endpoints via Swagger
# Open browser: http://localhost:8080/swagger

# View Kafka topics
# Open browser: http://localhost:8081

# Stop services
./scripts/stop.sh
```

## Handoff

**What the next agent needs from this task:**
- **Agent 7 (Verification)**: Will use docker-compose to start the solution and verify all functionality

**Key Files for Reference:**
- `docker-compose.yml` - Main orchestration file
- `src/CustomerManagement.API/Dockerfile` - API container definition
- `scripts/start.sh` - Startup script
- `DOCKER.md` - Docker documentation

**Verification Commands:**
```bash
# Start everything
./scripts/start.sh

# Check health
curl http://localhost:8080/health

# Access Swagger
open http://localhost:8080/swagger

# Stop everything
./scripts/stop.sh
```

## Notes

- Multi-stage Dockerfile optimizes image size
- Health checks ensure proper startup ordering
- Volumes persist MongoDB data between restarts
- Kafka UI provides visibility into message topics
- appsettings.Docker.json uses service names (kafka, mongodb) for DNS resolution
- All services on same network for communication
- Non-root user in container for security
- Port mapping allows local access to all services
- Scripts simplify common operations
