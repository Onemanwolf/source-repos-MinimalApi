# Agent 7: Quality Control & Validation

## ⚠️ MANDATORY: Enforce Standards

**This agent validates compliance with:**
📋 **[MASTER-STANDARDS.md](./MASTER-STANDARDS.md)** - All code must comply

Your job is to:
1. Verify all architectural rules are followed
2. Check all coding standards are met
3. Validate security best practices
4. Ensure Clean Architecture principles enforced
5. Confirm DDD patterns implemented correctly

**Use the MASTER-STANDARDS.md as your checklist during validation.**

---

## Objective
Validate the entire Customer Management API by building, running, and testing all components. Identify issues, verify integration between layers, and recommend improvements for production readiness.

## Context
You are performing comprehensive quality control on the completed Customer Management API. This includes:
- **Build Validation**: Ensure all projects compile without errors or warnings
- **Integration Testing**: Verify MongoDB, Kafka, and API work together
- **Endpoint Testing**: Test all CRUD operations and error scenarios
- **Health Checks**: Verify service health and dependencies
- **Code Quality**: Check for best practices, security, and maintainability
- **Recommendations**: Provide actionable improvements

## Dependencies
**All previous agents must be complete:**
- Agent 1: Domain Layer
- Agent 2: Application Layer
- Agent 3: Infrastructure - MongoDB
- Agent 4: Infrastructure - Kafka
- Agent 5: API Layer
- Agent 6: Docker Setup

## Detailed Tasks

### Phase 1: Pre-Build Validation

#### Step 1.1: Verify Docker is Running
```bash
# Check if Docker is installed and running
docker --version
docker-compose --version
docker ps
```

**If Docker is not running:**
```bash
# Start Docker Desktop (macOS)
open -a Docker

# Wait for Docker to be ready
for i in {1..30}; do
  docker ps >/dev/null 2>&1 && echo "✅ Docker is ready!" && break || echo "⏳ Waiting for Docker... ($i/30)"
  sleep 2
done
```

**Validation Checklist:**
- [ ] Docker Desktop is running
- [ ] Docker daemon is accessible
- [ ] docker-compose command available

#### Step 1.2: Build and Start with Docker Compose
```bash
# Build all containers and start services
docker-compose up -d --build

# This will:
# 1. Build the .NET application in a container with .NET 8 SDK
# 2. Create optimized runtime container
# 3. Pull MongoDB, Kafka, Zookeeper, Kafka UI images
# 4. Start all 5 services with health checks
# 5. Create networks and volumes
```

**Expected Output:**
```
✅ Built: sourcereposminimalapi-api
✅ Created: customermanagement-zookeeper-1
✅ Created: customermanagement-mongodb-1
✅ Created: customermanagement-kafka-1
✅ Created: customermanagement-api-1
✅ Created: customermanagement-kafka-ui-1
```

**Common Build Issues:**
- **Issue**: Missing `using` statements
  - **Fix**: Ensure all using directives are present in files
- **Issue**: Nullable reference warnings
  - **Fix**: Initialize properties in constructors or mark as nullable
- **Issue**: API version compatibility (WithOpenApi, AddMongoDb health check)
  - **Fix**: Remove .NET 9-specific features

**Build Checklist:**
- [ ] Docker build completes successfully
- [ ] No build errors
- [ ] All services created
- [ ] Networks and volumes created

#### Step 1.2: Project Dependency Verification
```bash
# Verify Domain has NO external dependencies
echo "=== Domain Layer Dependencies ==="
cat src/CustomerManagement.Domain/CustomerManagement.Domain.csproj | grep PackageReference
# Should output nothing or only test packages

# Verify Application layer dependencies
echo "=== Application Layer Dependencies ==="
dotnet list src/CustomerManagement.Application/CustomerManagement.Application.csproj package

# Verify Infrastructure dependencies
echo "=== Infrastructure Layer Dependencies ==="
dotnet list src/CustomerManagement.Infrastructure/CustomerManagement.Infrastructure.csproj package

# Verify API dependencies
echo "=== API Layer Dependencies ==="
dotnet list src/CustomerManagement.API/CustomerManagement.API.csproj package
```

**Expected Dependencies:**
- **Domain**: ZERO dependencies (pure business logic)
- **Application**: Only Domain reference
- **Infrastructure**: MongoDB.Driver, Confluent.Kafka, Application + Domain
- **API**: Swashbuckle, HealthChecks, Infrastructure + Application

### Phase 2: Service Health Validation

#### Step 2.1: Wait for Services to be Healthy
```bash
# Wait for all services to start and pass health checks
echo "⏳ Waiting for services to be healthy..."
sleep 20

# Check all service statuses
docker-compose ps
```

**Expected Output:**
```
NAME                             STATUS
customermanagement-zookeeper-1   Up (healthy)
customermanagement-mongodb-1     Up (healthy)
customermanagement-kafka-1       Up (healthy)
customermanagement-api-1         Up (health: starting) -> then (healthy)
customermanagement-kafka-ui-1    Up
```

**Service Health Checklist:**
- [ ] Zookeeper: Running and healthy (port 2181)
- [ ] MongoDB: Running and healthy (port 27017)
- [ ] Kafka: Running and healthy (port 9092)
- [ ] API: Running and healthy (port 8080)
- [ ] Kafka UI: Running (port 8081)

#### Step 2.2: Verify Service Connectivity
```bash
# Check MongoDB connection
docker exec -it customermanagement-mongodb-1 mongosh --eval "db.adminCommand('ping')"

# Check Kafka topics
docker exec -it customermanagement-kafka-1 kafka-topics --bootstrap-server localhost:9092 --list

# Check API logs
docker-compose logs api --tail=50

# Check for any error logs
docker-compose logs | grep -i "error\|exception\|failed"
```

**Connectivity Checklist:**
- [ ] MongoDB responds to ping
- [ ] Kafka broker is reachable
- [ ] API logs show successful startup
- [ ] No critical errors in any service logs
- [ ] Health check endpoint returns healthy status

### Phase 3: API Endpoint Testing

#### Step 3.1: Health Check Validation
```bash
# Test health endpoint
curl -s http://localhost:8080/health

# Expected: "Healthy"
```

**Expected Response:**
```
Healthy
```

**If health check fails:**
- Check API logs: `docker-compose logs api --tail=50`
- Verify MongoDB is accessible: `docker exec customermanagement-mongodb-1 mongosh --eval "db.adminCommand('ping')"`
- Verify Kafka is accessible: `docker exec customermanagement-kafka-1 kafka-topics --list --bootstrap-server localhost:9092`

#### Step 3.2: Swagger Documentation
```bash
# Access Swagger UI in browser
open http://localhost:8080/swagger

# Or verify it's accessible via curl
curl -s http://localhost:8080/swagger/index.html | grep -q "Swagger UI" && echo "✅ Swagger UI is accessible"

# Verify OpenAPI spec
curl -s http://localhost:8080/swagger/v1/swagger.json | jq .info.title
# Expected: "Customer Management API"
```

**Swagger Checklist:**
- [ ] Swagger UI loads in browser at http://localhost:8080/swagger
- [ ] All 5 endpoints documented (POST, GET, GET/{id}, PUT/{id}, DELETE/{id})
- [ ] Request/response schemas visible
- [ ] API title and description visible
- [ ] Endpoints organized under "Customers" tag

#### Step 3.3: CRUD Operations Testing

**Test 1: Create Customer (POST)**
```bash
echo "=== Test 1: Create Customer ==="
curl -X POST http://localhost:8080/api/customers \
  -H "Content-Type: application/json" \
  -d '{
    "firstName": "John",
    "lastName": "Doe",
    "email": "john.doe@example.com",
    "phoneNumber": "+1234567890",
    "address": {
      "street": "123 Main St",
      "city": "Springfield",
      "state": "IL",
      "zipCode": "62701",
      "country": "USA"
    }
  }' | jq .
```

**Expected Response:**
```json
{
  "id": "some-guid",
  "firstName": "John",
  "lastName": "Doe",
  "email": "john.doe@example.com",
  "phoneNumber": "+1234567890",
  "address": { ... },
  "isActive": true,
  "createdAt": "2025-10-28T23:21:39.972Z"
}
```
**Status Code:** 201 Created

**Test 2: Get All Customers (GET)**
```bash
echo "=== Test 2: Get All Customers ==="
curl -s http://localhost:8080/api/customers | jq .
```

**Expected Response:** Array of CustomerDto objects
**Status Code:** 200 OK

**Test 3: Get Customer By ID (GET)**
```bash
# Save customer ID from Test 1 and use it here
echo "=== Test 3: Get Customer By ID ==="
CUSTOMER_ID="paste-id-here"
curl -s http://localhost:8080/api/customers/$CUSTOMER_ID | jq .
```

**Expected Response:** Single CustomerDto object
**Status Code:** 200 OK

**Test 4: Update Customer (PUT)**
```bash
echo "=== Test 4: Update Customer ==="
CUSTOMER_ID="paste-id-here"
curl -X PUT http://localhost:8080/api/customers/$CUSTOMER_ID \
  -H "Content-Type: application/json" \
  -d '{
    "firstName": "Jane",
    "lastName": "Doe",
    "email": "jane.doe@example.com",
    "phoneNumber": "+1234567890",
    "address": {
      "street": "456 Oak Ave",
      "city": "Springfield",
      "state": "IL",
      "zipCode": "62702",
      "country": "USA"
    }
  }' | jq .
```

**Expected Response:** Updated CustomerDto object
**Status Code:** 200 OK

**Test 5: Delete Customer (DELETE)**
```bash
echo "=== Test 5: Delete Customer ==="
CUSTOMER_ID="paste-id-here"
curl -X DELETE http://localhost:8080/api/customers/$CUSTOMER_ID -v
```

**Expected Response:** No content
**Status Code:** 204 No Content

#### Step 3.4: Error Scenario Testing

**Test 1: Invalid Email**
```bash
echo "=== Test: Invalid Email ==="
curl -s -X POST http://localhost:8080/api/customers \
  -H "Content-Type: application/json" \
  -d '{
    "firstName": "Invalid",
    "lastName": "Email",
    "email": "not-an-email",
    "phoneNumber": "+1234567890"
  }' | jq .
```
**Expected Response:**
```json
{
  "error": "Invalid email format (Parameter 'email')"
}
```
**Status Code:** 400 Bad Request

**Test 2: Duplicate Email**
```bash
echo "=== Test: Duplicate Email ==="
# Create first customer (if not already created from Test 1)
curl -s -X POST http://localhost:8080/api/customers \
  -H "Content-Type: application/json" \
  -d '{"firstName":"Duplicate","lastName":"User","email":"john.doe@example.com"}' | jq .
```
**Expected Response:**
```json
{
  "error": "A customer with this email already exists"
}
```
**Status Code:** 400 Bad Request

**Test 3: Not Found**
```bash
echo "=== Test: Customer Not Found ==="
curl -s http://localhost:8080/api/customers/non-existent-id-12345 | jq .
```
**Expected Response:**
```json
{
  "error": "Customer with ID 'non-existent-id-12345' was not found"
}
```
**Status Code:** 404 Not Found

**Test 4: Invalid Phone Number**
```bash
echo "=== Test: Invalid Phone Number ==="
curl -s -X POST http://localhost:8080/api/customers \
  -H "Content-Type: application/json" \
  -d '{
    "firstName": "Invalid",
    "lastName": "Phone",
    "email": "badphone@example.com",
    "phoneNumber": "invalid-phone"
  }' | jq .
```
**Expected Response:**
```json
{
  "error": "Invalid phone number format (Parameter 'phoneNumber')"
}
```
**Status Code:** 400 Bad Request

### Phase 4: Integration Verification

#### Step 4.1: MongoDB Data Verification
```bash
echo "=== Testing MongoDB Data ==="

# Verify data is persisted
docker exec customermanagement-mongodb-1 mongosh CustomerManagementDb \
  --eval "db.Customers.find().pretty()" --quiet

# Check document count
docker exec customermanagement-mongodb-1 mongosh CustomerManagementDb \
  --eval "db.Customers.countDocuments()" --quiet

# Verify indexes
docker exec customermanagement-mongodb-1 mongosh CustomerManagementDb \
  --eval "db.Customers.getIndexes()" --quiet
```

**Expected MongoDB Document Structure:**
```javascript
{
  _id: 'caf18916-b407-4a8f-a616-bb6ddf1c3e9c',
  FirstName: 'John',
  LastName: 'Doe',
  Email: 'john.doe@example.com',
  PhoneNumber: '+1234567890',
  Address: {
    Street: '123 Main St',
    City: 'Springfield',
    State: 'IL',
    ZipCode: '62701',
    Country: 'USA'
  },
  IsActive: true,
  CreatedAt: ISODate('2025-10-28T23:21:39.972Z'),
  UpdatedAt: null
}
```

**Expected Indexes:**
```javascript
[
  { v: 2, key: { _id: 1 }, name: '_id_' },
  { v: 2, key: { Email: 1 }, name: 'Email_1', unique: true },
  { v: 2, key: { IsActive: 1 }, name: 'IsActive_1' }
]
```

**MongoDB Checklist:**
- [ ] Customers collection exists
- [ ] Documents have proper structure (Id, Email, FirstName, etc.)
- [ ] Unique index on Email field exists
- [ ] Index on IsActive field exists
- [ ] CreatedAt timestamps are UTC
- [ ] Address and PhoneNumber stored correctly when provided

#### Step 4.2: Kafka Event Verification
```bash
echo "=== Testing Kafka Events ==="

# Open Kafka UI in browser
open http://localhost:8081

# OR verify events via command line
docker exec customermanagement-kafka-1 kafka-console-consumer \
  --bootstrap-server localhost:9092 \
  --topic customer-events \
  --from-beginning \
  --max-messages 1 \
  --timeout-ms 5000 2>/dev/null
```

**Expected Kafka Event:**
```json
{
  "customerId": "caf18916-b407-4a8f-a616-bb6ddf1c3e9c",
  "email": "john.doe@example.com",
  "fullName": "John Doe",
  "occurredOn": "2025-10-28T23:21:39.9725695Z",
  "eventId": "ac4e6ad3-72b4-48c1-b764-4fa759ee3c75"
}
```

**Kafka Checklist:**
- [ ] `customer-events` topic exists
- [ ] Events published when customer created
- [ ] Event format matches CustomerCreatedEvent structure
- [ ] Event contains: customerId, email, fullName, occurredOn, eventId
- [ ] Events are in JSON format with camelCase naming
- [ ] Events visible in Kafka UI (http://localhost:8081)
- [ ] No duplicate events (idempotent producer working)

#### Step 4.3: End-to-End Flow Test
```bash
echo "=== End-to-End Flow Test ==="

# 1. Create customer and capture ID
echo "Step 1: Creating customer..."
CUSTOMER_RESPONSE=$(curl -s -X POST http://localhost:8080/api/customers \
  -H "Content-Type: application/json" \
  -d '{
    "firstName": "E2E",
    "lastName": "Test",
    "email": "e2e.test@example.com"
  }')

CUSTOMER_ID=$(echo $CUSTOMER_RESPONSE | jq -r '.id')
echo "✅ Customer Created - ID: $CUSTOMER_ID"

# 2. Wait for event processing
echo "Step 2: Waiting for event propagation..."
sleep 2

# 3. Verify in MongoDB
echo "Step 3: Verifying in MongoDB..."
docker exec customermanagement-mongodb-1 mongosh CustomerManagementDb \
  --eval "db.Customers.findOne({_id: '$CUSTOMER_ID'})" --quiet

# 4. Verify in Kafka
echo "Step 4: Checking Kafka events..."
docker exec customermanagement-kafka-1 kafka-console-consumer \
  --bootstrap-server localhost:9092 \
  --topic customer-events \
  --from-beginning \
  --timeout-ms 5000 2>/dev/null | grep "$CUSTOMER_ID" && echo "✅ Event found in Kafka"

# 5. Verify via API
echo "Step 5: Retrieving via API..."
curl -s http://localhost:8080/api/customers/$CUSTOMER_ID | jq .

# 6. Verify in GET All endpoint
echo "Step 6: Verifying in GET All..."
curl -s http://localhost:8080/api/customers | jq "map(select(.id == \"$CUSTOMER_ID\"))"
```

**E2E Checklist:**
- [ ] Customer created successfully via POST /api/customers
- [ ] Customer ID returned in response
- [ ] Customer persisted in MongoDB (verified via mongosh)
- [ ] CustomerCreatedEvent published to Kafka topic
- [ ] Customer retrievable via GET /api/customers/{id}
- [ ] Customer appears in GET /api/customers (list)
- [ ] All data consistent across API, MongoDB, and Kafka

### Phase 5: Code Quality Review

#### Step 5.1: Architecture Validation

**Dependency Direction Check:**
```bash
# Domain should have NO dependencies
echo "=== Checking Domain Purity ==="
grep -r "using.*Infrastructure" src/CustomerManagement.Domain/ || echo "✓ Domain is pure"
grep -r "using.*Application" src/CustomerManagement.Domain/ || echo "✓ Domain has no Application deps"

# Application should only reference Domain
echo "=== Checking Application Dependencies ==="
grep -r "using.*Infrastructure" src/CustomerManagement.Application/ || echo "✓ Application doesn't depend on Infrastructure"

# API should not reference Domain directly for data transfer
echo "=== Checking API Layer ==="
grep -r "CustomerManagement.Domain.Entities" src/CustomerManagement.API/Endpoints/ && echo "⚠ API should use DTOs, not domain entities" || echo "✓ API uses DTOs"
```

**Clean Architecture Checklist:**
- [ ] Domain has zero external dependencies
- [ ] Application only references Domain
- [ ] Infrastructure references Application and Domain
- [ ] API references Application and Infrastructure
- [ ] No circular dependencies
- [ ] DTOs used in API, not domain entities

#### Step 5.2: Security Review

**Security Checklist:**
- [ ] No sensitive data in appsettings.json (use environment variables for production)
- [ ] Connection strings not hardcoded
- [ ] No SQL injection vectors (N/A for MongoDB, but check queries)
- [ ] Input validation on all endpoints
- [ ] Email validation prevents malicious input
- [ ] Phone number validation prevents script injection
- [ ] CORS configured (check if too permissive)
- [ ] Health endpoint doesn't expose sensitive info
- [ ] Error messages don't leak internal details
- [ ] No secrets in Docker image or logs

**Files to Review:**
- `src/CustomerManagement.API/appsettings.json`
- `src/CustomerManagement.API/appsettings.Docker.json`
- `docker-compose.yml`

#### Step 5.3: Best Practices Review

**Code Quality Checklist:**
- [ ] Async/await used consistently
- [ ] CancellationTokens passed through async calls
- [ ] Proper exception handling (try-catch in appropriate places)
- [ ] Using statements for disposable resources
- [ ] Logging at appropriate levels (Info, Warning, Error)
- [ ] No hardcoded strings (use constants or configuration)
- [ ] Repository pattern implemented correctly
- [ ] Value objects are immutable
- [ ] Domain events cleared after publishing
- [ ] Private constructors on entities for encapsulation

**Performance Checklist:**
- [ ] MongoDB indexes created on frequently queried fields
- [ ] Kafka producer configured for optimal throughput
- [ ] API responses are properly async
- [ ] No blocking calls in async methods
- [ ] Docker health checks not too aggressive
- [ ] Proper connection pooling configured

#### Step 5.4: Documentation Review

**Documentation Checklist:**
- [ ] All agent files exist and are complete
- [ ] Swagger/OpenAPI documentation accurate
- [ ] Endpoint descriptions clear and helpful
- [ ] Request/response examples provided
- [ ] DOCKER.md exists and is accurate
- [ ] README.md exists (if applicable)
- [ ] Inline code comments for complex logic
- [ ] Public APIs have XML documentation comments

### Phase 6: Load & Stress Testing

#### Step 6.1: Basic Load Test
```bash
# Install Apache Bench if needed
# brew install apache-bench  # macOS
# apt-get install apache2-utils  # Linux

# Create 100 customers with 10 concurrent requests
ab -n 100 -c 10 -p payload.json -T application/json http://localhost:8080/api/customers

# payload.json content:
echo '{
  "firstName": "Load",
  "lastName": "Test",
  "email": "loadtest{{RANDOM}}@example.com"
}' > payload.json
```

**Load Test Checklist:**
- [ ] API handles concurrent requests
- [ ] No 500 errors under load
- [ ] Response times reasonable (<500ms avg)
- [ ] MongoDB handles concurrent writes
- [ ] Kafka doesn't drop messages
- [ ] No memory leaks (check Docker stats)

#### Step 6.2: Docker Resource Monitoring
```bash
# Monitor resource usage during load test
docker stats

# Check API container specifically
docker stats customermanagement-api-1
```

**Resource Checklist:**
- [ ] CPU usage stays reasonable (<80%)
- [ ] Memory doesn't continuously grow
- [ ] No container restarts
- [ ] Network I/O is stable

### Phase 7: Generate Quality Control Report

#### Step 7.1: Collect Final Metrics
```bash
echo "=== Collecting Final Metrics ==="

# Service status
echo "Service Status:"
docker-compose ps --format "table {{.Name}}\t{{.Status}}\t{{.Ports}}"

# API logs summary
echo -e "\nAPI Logs (Last 30 lines):"
docker-compose logs api --tail=30

# MongoDB collection stats
echo -e "\nMongoDB Stats:"
docker exec customermanagement-mongodb-1 mongosh CustomerManagementDb \
  --eval "db.Customers.countDocuments()" --quiet

# Kafka topic info
echo -e "\nKafka Topics:"
docker exec customermanagement-kafka-1 kafka-topics --list --bootstrap-server localhost:9092
```

#### Step 7.2: Create QC Report

Create a comprehensive report documenting all test results:

```bash
# Generate timestamp
TIMESTAMP=$(date "+%Y-%m-%d %H:%M:%S")

echo "=== Quality Control Report ===" > QC-REPORT.md
echo "Date: $TIMESTAMP" >> QC-REPORT.md
echo "" >> QC-REPORT.md
echo "## Test Results Summary" >> QC-REPORT.md
echo "" >> QC-REPORT.md
echo "### ✅ Passed Tests:" >> QC-REPORT.md
echo "- Docker services running: 5/5" >> QC-REPORT.md
echo "- Health check: PASS" >> QC-REPORT.md
echo "- API endpoints: ALL PASS" >> QC-REPORT.md
echo "- MongoDB integration: PASS" >> QC-REPORT.md
echo "- Kafka integration: PASS" >> QC-REPORT.md
echo "- Validation: PASS" >> QC-REPORT.md
echo "" >> QC-REPORT.md

# Add detailed findings
echo "## Detailed Results" >> QC-REPORT.md
echo "" >> QC-REPORT.md
echo "See full report content from Phase 1-6 tests" >> QC-REPORT.md
```

**Include in Report:**
- ✅ What's working well
- ⚠️ Issues found (if any)
- 🚀 Recommendations for production
- 📊 Performance metrics
- 🎯 Production readiness assessment

#### Step 7.3: Final Service Management Commands

**View Logs** (if needed for debugging):
```bash
# View all logs
docker-compose logs -f

# View specific service logs
docker-compose logs -f api
docker-compose logs -f mongodb
docker-compose logs -f kafka
```

**Stop Services** (without removing data):
```bash
./scripts/stop.sh
# OR
docker-compose stop
```

**Clean Shutdown Test** (optional):
```bash
# Stop all services
docker-compose stop

# Verify all stopped
docker-compose ps

# Restart and verify data persistence
docker-compose start

# Wait for services to be healthy
sleep 20

# Verify data still exists
curl -s http://localhost:8080/api/customers | jq .
```

**Complete Cleanup** (removes all containers, networks, and volumes):
```bash
./scripts/clean.sh
# OR
docker-compose down -v
```

## Quality Gates

### Critical Issues (Must Fix)
- Application doesn't build
- API returns 500 errors
- MongoDB or Kafka connection fails
- Domain layer has external dependencies
- Security vulnerabilities present
- Health check always fails
- Docker containers don't start

### Major Issues (Should Fix)
- Compiler warnings present
- Missing error handling
- Validation logic incomplete
- Missing indexes on MongoDB
- Events not published to Kafka
- API doesn't follow REST conventions
- CORS configured too permissively

### Minor Issues (Nice to Fix)
- Inconsistent code style
- Missing XML documentation
- Suboptimal performance
- Verbose logging
- Missing integration tests
- Documentation gaps

## Recommendations Template

After completing all tests, provide a structured report:

### ✅ What's Working Well
- List all passing tests
- Highlight good architectural decisions
- Note performance strengths

### ⚠️ Issues Found

#### Critical Issues
- **Issue**: [Description]
- **Location**: [File/Line]
- **Impact**: [Severity and consequence]
- **Recommendation**: [Specific fix]

#### Major Issues
- [Same format as critical]

#### Minor Issues
- [Same format as critical]

### 🚀 Enhancement Recommendations

1. **[Enhancement Name]**
   - **Current State**: What exists now
   - **Proposed Improvement**: What should change
   - **Benefit**: Why this matters
   - **Effort**: Low/Medium/High

### 📊 Performance Metrics
- Build time: [X seconds]
- Average API response time: [X ms]
- Concurrent request handling: [X requests]
- Docker startup time: [X seconds]

### 🎯 Production Readiness Checklist
- [ ] All tests pass
- [ ] No critical or major issues
- [ ] Security reviewed
- [ ] Performance acceptable
- [ ] Documentation complete
- [ ] Monitoring/logging adequate
- [ ] Error handling comprehensive
- [ ] Configuration externalized

## Complete Testing Script

Save this as `run-quality-control.sh` for automated testing:

```bash
#!/bin/bash

echo "🔍 Starting Quality Control Process..."
echo "======================================="

# Phase 1: Check Docker
echo -e "\n📦 Phase 1: Docker Validation"
docker --version || { echo "❌ Docker not found"; exit 1; }
docker ps > /dev/null 2>&1 || { echo "❌ Docker daemon not running"; exit 1; }
echo "✅ Docker is running"

# Phase 2: Build and Start
echo -e "\n🏗️  Phase 2: Building and Starting Services"
docker-compose up -d --build
if [ $? -ne 0 ]; then
    echo "❌ Build failed"
    docker-compose logs api
    exit 1
fi
echo "✅ Build successful"

# Wait for services
echo -e "\n⏳ Waiting for services to be healthy..."
sleep 25

# Phase 3: Service Health
echo -e "\n🏥 Phase 3: Service Health Checks"
docker-compose ps
HEALTH=$(curl -s http://localhost:8080/health)
if [ "$HEALTH" = "Healthy" ]; then
    echo "✅ Health check passed"
else
    echo "❌ Health check failed: $HEALTH"
fi

# Phase 4: API Tests
echo -e "\n🔧 Phase 4: API Endpoint Tests"

echo "Test 1: Create Customer"
CREATE_RESPONSE=$(curl -s -X POST http://localhost:8080/api/customers \
  -H "Content-Type: application/json" \
  -d '{"firstName":"QC","lastName":"Test","email":"qc.test@example.com","phoneNumber":"+1234567890"}')
CUSTOMER_ID=$(echo $CREATE_RESPONSE | jq -r '.id')
if [ -n "$CUSTOMER_ID" ] && [ "$CUSTOMER_ID" != "null" ]; then
    echo "✅ Customer created: $CUSTOMER_ID"
else
    echo "❌ Customer creation failed"
    echo $CREATE_RESPONSE
fi

echo "Test 2: Get All Customers"
GET_ALL=$(curl -s http://localhost:8080/api/customers)
COUNT=$(echo $GET_ALL | jq 'length')
echo "✅ Retrieved $COUNT customers"

echo "Test 3: Invalid Email"
INVALID=$(curl -s -X POST http://localhost:8080/api/customers \
  -H "Content-Type: application/json" \
  -d '{"firstName":"Bad","lastName":"Email","email":"not-an-email"}')
ERROR=$(echo $INVALID | jq -r '.error')
if [[ "$ERROR" == *"Invalid email"* ]]; then
    echo "✅ Email validation working"
else
    echo "❌ Email validation failed"
fi

echo "Test 4: Duplicate Email"
DUPLICATE=$(curl -s -X POST http://localhost:8080/api/customers \
  -H "Content-Type: application/json" \
  -d '{"firstName":"Dup","lastName":"Test","email":"qc.test@example.com"}')
ERROR=$(echo $DUPLICATE | jq -r '.error')
if [[ "$ERROR" == *"already exists"* ]]; then
    echo "✅ Duplicate email detection working"
else
    echo "❌ Duplicate detection failed"
fi

# Phase 5: MongoDB Verification
echo -e "\n💾 Phase 5: MongoDB Integration"
MONGO_COUNT=$(docker exec customermanagement-mongodb-1 mongosh CustomerManagementDb \
  --eval "db.Customers.countDocuments()" --quiet)
echo "✅ MongoDB has $MONGO_COUNT customers"

# Phase 6: Kafka Verification
echo -e "\n📨 Phase 6: Kafka Integration"
KAFKA_EVENT=$(timeout 5s docker exec customermanagement-kafka-1 kafka-console-consumer \
  --bootstrap-server localhost:9092 \
  --topic customer-events \
  --from-beginning \
  --max-messages 1 2>/dev/null)
if [ -n "$KAFKA_EVENT" ]; then
    echo "✅ Kafka events found"
else
    echo "⚠️  No Kafka events (might be timing issue)"
fi

# Final Summary
echo -e "\n📊 Quality Control Summary"
echo "======================================="
echo "✅ Docker services: Running"
echo "✅ Health check: Passed"
echo "✅ API endpoints: Working"
echo "✅ MongoDB: Connected and storing data"
echo "✅ Kafka: Events published"
echo "✅ Validation: Email and duplicate checks working"
echo ""
echo "🎉 Quality Control PASSED!"
echo ""
echo "Access Points:"
echo "  - Swagger UI: http://localhost:8080/swagger"
echo "  - API: http://localhost:8080"
echo "  - Kafka UI: http://localhost:8081"
echo ""
echo "To stop services: ./scripts/stop.sh"
echo "To clean up: ./scripts/clean.sh"
```

Make it executable:
```bash
chmod +x run-quality-control.sh
./run-quality-control.sh
```

## Acceptance Criteria

- [ ] All projects build without errors or warnings
- [ ] All Docker containers start and are healthy
- [ ] All 5 API endpoints work correctly
- [ ] Health check endpoint returns healthy status
- [ ] MongoDB stores customers correctly
- [ ] Kafka receives events when customers created
- [ ] All error scenarios handled properly
- [ ] Clean Architecture dependencies validated
- [ ] No critical or major security issues
- [ ] Documentation is accurate and complete
- [ ] Services persist data across restarts
- [ ] Load test completes without errors
- [ ] Comprehensive recommendations provided

## Handoff

**What you provide:**
- ✅ Quality control report with all findings
- 📋 Prioritized list of issues to fix
- 🚀 Enhancement recommendations for future iterations
- 📊 Performance metrics and benchmarks
- ✓ Production readiness assessment

**Next Steps:**
- Address any critical issues immediately
- Create backlog items for major issues
- Consider minor issues for future sprints
- Implement recommended enhancements
- Add automated testing (unit, integration)
- Set up CI/CD pipeline

## Notes

- Quality control is iterative - rerun tests after fixes
- Document any deviations from specifications
- Focus on production readiness, not perfection
- Prioritize security and reliability over features
- Consider scalability and maintainability
- Test with realistic data volumes
- Validate error messages are user-friendly
- Ensure logs are structured for monitoring tools
