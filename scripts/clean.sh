#!/bin/bash

echo "🧹 Cleaning up Customer Management API..."
echo "========================================"

# Stop and remove all containers, networks, and volumes
docker-compose down -v

echo ""
echo "✅ Cleanup complete"
echo "   - Containers removed"
echo "   - Networks removed"
echo "   - Volumes removed (data cleared)"
echo ""
echo "To start again: ./scripts/start.sh"
