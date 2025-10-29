# Customer Management API - Agent Implementation Guide

This directory contains step-by-step implementation guides for building a production-ready Customer Management API using Clean Architecture and Domain-Driven Design principles.

---

## 🎯 START HERE: Master Standards

**⚠️ BEFORE implementing any agent, you MUST read:**

### 📋 [MASTER-STANDARDS.md](./MASTER-STANDARDS.md)

This comprehensive document defines **mandatory** standards for:
- ✅ Clean Architecture principles and dependency rules
- ✅ Domain-Driven Design building blocks (Entities, Value Objects, Aggregates, Specifications)
- ✅ .NET 8.0 coding standards and naming conventions
- ✅ Layer-specific requirements and restrictions
- ✅ Design patterns (Result, Repository, Factory, Specification, Mapper)
- ✅ Security best practices
- ✅ Testing standards
- ✅ Documentation requirements

**All code must comply with these standards.** Agent 7 (Quality Control) validates compliance.

---

## Architecture Overview

```
┌─────────────────────────────────────────────────┐
│                   API Layer                     │
│         (Minimal API + Swagger)                 │
└──────────────────┬──────────────────────────────┘
                   │
┌──────────────────▼──────────────────────────────┐
│             Application Layer                   │
│    (Use Cases, DTOs, Orchestration)            │
└──────────────────┬──────────────────────────────┘
                   │
        ┌──────────┴──────────┐
        ▼                     ▼
┌───────────────┐    ┌───────────────┐
│ Infrastructure│    │     Domain    │
│   (MongoDB &  │◄───┤     Layer     │
│     Kafka)    │    │  (Pure Logic) │
└───────────────┘    └───────────────┘
```

## Implementation Order

Execute agents in sequential order for proper dependency management:

### 🟢 Agent 1: Domain Layer (Foundation)
**File**: `AGENT-1-DOMAIN-LAYER.md`
**Dependencies**: None
**Duration**: ~30-45 minutes

Creates the core business logic layer with:
- Base entity and domain event classes
- Value Objects (Email, PhoneNumber, Address)
- Customer aggregate root
- Specification pattern implementation
- Repository interface
- Domain exceptions

**Why First**: Domain layer has zero dependencies and forms the foundation for all other layers.

---

### 🟢 Agent 2: Application Layer (Orchestration)
**File**: `AGENT-2-APPLICATION-LAYER.md`
**Dependencies**: Agent 1
**Duration**: ~30-45 minutes

Implements the use case orchestration layer with:
- DTOs for data transfer
- Result pattern for error handling
- Use case handlers (Create, Get, Update, Delete)
- Customer service
- Message publisher interface
- Mapping extensions

**Why Second**: Application depends only on Domain and provides contracts for Infrastructure.

---

### 🟡 Agent 3: Infrastructure - MongoDB (Persistence)
**File**: `AGENT-3-INFRASTRUCTURE-MONGODB.md`
**Dependencies**: Agents 1, 2
**Duration**: ~20-30 minutes

Implements database persistence with:
- MongoDB configuration
- Database context
- Document models
- Entity/Document mappers
- Repository implementation
- Dependency injection setup

**Why Third**: Implements contracts defined in Domain and Application layers.

---

### 🟡 Agent 4: Infrastructure - Kafka (Messaging)
**File**: `AGENT-4-INFRASTRUCTURE-KAFKA.md`
**Dependencies**: Agents 1, 2, 3
**Duration**: ~20-30 minutes

Implements event publishing with:
- Kafka configuration
- Message producer
- Health checks
- Idempotent delivery
- Error handling

**Why Fourth**: Implements message publisher contract from Application layer.

---

### 🔵 Agent 5: API Layer (HTTP Endpoints)
**File**: `AGENT-5-API-LAYER.md`
**Dependencies**: Agents 1, 2, 3, 4
**Duration**: ~30-40 minutes

Creates the HTTP API with:
- Minimal API endpoints (5 CRUD operations)
- Global exception handler
- Swagger configuration
- Health checks
- CORS configuration
- Environment-specific settings

**Why Fifth**: API layer is the outermost layer, depending on all inner layers.

---

### 🐳 Agent 6: Docker Setup (Containerization)
**File**: `AGENT-6-DOCKER-SETUP.md`
**Dependencies**: All previous agents
**Duration**: ~30-40 minutes

Sets up containerized environment with:
- Multi-stage Dockerfile
- Docker Compose orchestration
- Services: MongoDB, Kafka, Zookeeper, API, Kafka UI
- Startup scripts
- Health checks and dependencies
- Volume management

**Why Sixth**: Requires complete application to containerize and orchestrate.

---

### ✅ Agent 7: Quality Control (Validation)
**File**: `AGENT-7-QUALITY-CONTROL.md`
**Dependencies**: All agents complete
**Duration**: ~45-60 minutes

Performs comprehensive validation:
- Build verification (zero warnings)
- Docker environment testing
- API endpoint testing (CRUD + errors)
- MongoDB integration validation
- Kafka event verification
- End-to-end flow testing
- Code quality review
- Security assessment
- Load testing
- Production readiness checklist

**Why Last**: Validates the entire completed system and provides improvement recommendations.

---

## Quick Start

```bash
# 1. Clone/Navigate to project directory
cd /Users/timoleson/source:repos:MinimalApi

# 2. Follow agents in order
# Start with Agent 1, complete all tasks, then move to Agent 2, etc.

# 3. After Agent 6, you should be able to run:
./scripts/start.sh

# 4. Access Swagger UI at:
open http://localhost:8080/swagger

# 5. Run Quality Control (Agent 7) to validate everything
```

## Technology Stack

| Component | Technology | Version |
|-----------|-----------|---------|
| Framework | .NET | 8.0 |
| API Style | Minimal API | - |
| Database | MongoDB | 7.0+ |
| Messaging | Apache Kafka | 7.5.0 |
| Documentation | Swagger/OpenAPI | - |
| Containerization | Docker + Compose | - |

## Architecture Patterns

- **Clean Architecture**: Dependency rule enforced (inner layers independent)
- **Domain-Driven Design**: Rich domain models, value objects, aggregate roots
- **Repository Pattern**: Data access abstraction
- **Specification Pattern**: Composable business rules
- **Result Pattern**: Functional error handling
- **Domain Events**: Event-driven cross-cutting concerns
- **CQRS Lite**: Separate read/write models in Application layer

## Project Structure

```
CustomerManagement/
├── src/
│   ├── CustomerManagement.Domain/          # Agent 1
│   │   ├── Entities/
│   │   ├── ValueObjects/
│   │   ├── Events/
│   │   ├── Specifications/
│   │   ├── Repositories/
│   │   └── Exceptions/
│   │
│   ├── CustomerManagement.Application/     # Agent 2
│   │   ├── DTOs/
│   │   ├── Common/
│   │   ├── UseCases/
│   │   ├── Services/
│   │   ├── Interfaces/
│   │   └── Extensions/
│   │
│   ├── CustomerManagement.Infrastructure/  # Agents 3 & 4
│   │   ├── MongoDB/
│   │   │   ├── Configuration/
│   │   │   ├── Context/
│   │   │   ├── Documents/
│   │   │   ├── Mappers/
│   │   │   └── Repositories/
│   │   ├── Kafka/
│   │   │   ├── Configuration/
│   │   │   ├── Producers/
│   │   │   └── HealthChecks/
│   │   └── Extensions/
│   │
│   └── CustomerManagement.API/             # Agent 5
│       ├── Endpoints/
│       ├── Middleware/
│       ├── Extensions/
│       └── appsettings.json
│
├── scripts/                                # Agent 6
│   ├── start.sh
│   ├── stop.sh
│   └── clean.sh
│
├── docker-compose.yml                      # Agent 6
├── Dockerfile                              # Agent 6
├── .dockerignore                           # Agent 6
└── CustomerManagement.sln
```

## API Endpoints

Once complete, the API will expose:

```
POST   /api/customers              Create new customer
GET    /api/customers              Get all customers
GET    /api/customers/{id}         Get customer by ID
PUT    /api/customers/{id}         Update customer
DELETE /api/customers/{id}         Delete customer
GET    /health                     Health check
GET    /swagger                    API documentation
```

## Service Ports

| Service | Port | URL |
|---------|------|-----|
| API | 8080 | http://localhost:8080 |
| Swagger | 8080 | http://localhost:8080/swagger |
| MongoDB | 27017 | mongodb://localhost:27017 |
| Kafka | 9092 | localhost:9092 |
| Kafka UI | 8081 | http://localhost:8081 |
| Zookeeper | 2181 | localhost:2181 |

## Validation Checklist

After completing all agents, verify:

- [ ] Solution builds without errors/warnings
- [ ] All Docker containers start healthy
- [ ] Swagger UI loads at http://localhost:8080/swagger
- [ ] Health check returns healthy status
- [ ] Can create customer via POST endpoint
- [ ] Customer appears in MongoDB
- [ ] Event published to Kafka topic
- [ ] Can retrieve customer via GET endpoint
- [ ] Can update customer via PUT endpoint
- [ ] Can delete customer via DELETE endpoint
- [ ] Error handling works (invalid email, duplicates, not found)
- [ ] Domain layer has zero external dependencies
- [ ] Clean Architecture rules enforced

## Troubleshooting

### Build Issues
```bash
dotnet clean
dotnet restore
dotnet build --no-incremental
```

### Docker Issues
```bash
# Stop and remove everything
./scripts/clean.sh

# Restart fresh
./scripts/start.sh
```

### MongoDB Connection Issues
```bash
docker exec -it customermanagement-mongodb-1 mongosh --eval "db.adminCommand('ping')"
```

### Kafka Connection Issues
```bash
docker exec -it customermanagement-kafka-1 kafka-topics --bootstrap-server localhost:9092 --list
```

## Development Tips

1. **Follow Agent Order**: Don't skip ahead - dependencies matter
2. **Test After Each Agent**: Validate each layer before moving to next
3. **Use Swagger**: Test endpoints interactively via Swagger UI
4. **Check Logs**: Use `docker-compose logs` to debug issues
5. **Run Agent 7**: Quality control will catch issues early

## Additional Resources

- [Clean Architecture by Robert C. Martin](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- [Domain-Driven Design Reference](https://www.domainlanguage.com/ddd/reference/)
- [Minimal APIs in .NET](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis)
- [MongoDB .NET Driver](https://www.mongodb.com/docs/drivers/csharp/current/)
- [Confluent Kafka .NET](https://docs.confluent.io/kafka-clients/dotnet/current/overview.html)

## Contributing

When extending this project:
1. Maintain Clean Architecture boundaries
2. Keep Domain layer pure (no dependencies)
3. Use value objects for type safety
4. Emit domain events for side effects
5. Write integration tests
6. Update Agent 7 validation tests

## Support

For issues or questions about the agents:
1. Review the specific agent markdown file
2. Check acceptance criteria in each agent
3. Run Agent 7 for comprehensive validation
4. Review testing instructions in each agent

---

**Total Implementation Time**: ~3-4 hours (all agents)
**Difficulty Level**: Intermediate to Advanced
**Prerequisites**: .NET 8 SDK, Docker Desktop
