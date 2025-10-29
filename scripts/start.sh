#!/bin/bash

echo "🚀 Starting Customer Management API..."
echo "====================================="

# Build and start all services
docker-compose up --build -d

echo ""
echo "✅ Services starting..."
echo ""
echo "Waiting for services to be healthy..."

# Wait for services to be ready
sleep 10

echo ""
echo "📊 Service Status:"
docker-compose ps

echo ""
echo "🌐 Access Points:"
echo "  - API:        http://localhost:8080"
echo "  - Swagger:    http://localhost:8080/swagger"
echo "  - Health:     http://localhost:8080/health"
echo "  - Kafka UI:   http://localhost:8081"
echo "  - MongoDB:    mongodb://localhost:27017"
echo ""
echo "📝 View logs: docker-compose logs -f"
echo "🛑 Stop:      ./scripts/stop.sh"
echo "🧹 Clean:     ./scripts/clean.sh"
