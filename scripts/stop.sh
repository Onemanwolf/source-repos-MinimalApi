#!/bin/bash

echo "🛑 Stopping Customer Management API..."
echo "====================================="

docker-compose stop

echo ""
echo "✅ All services stopped"
echo ""
echo "To remove containers: ./scripts/clean.sh"
