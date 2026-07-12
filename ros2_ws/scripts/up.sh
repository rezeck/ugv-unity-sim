#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."

if [[ ! -f .env ]]; then
  cp .env.example .env
fi

# Fresh bridge avoids stale unity_tcp_endpoint nodes after Unity Play/Stop cycles.
docker compose down ros_bridge >/dev/null 2>&1 || true
docker compose up -d ros_bridge "$@"

echo "Bridge running on port ${ROS_TCP_PORT:-10000}."
echo "RViz: ./scripts/rviz.sh  (runs inside bridge container)"
echo "If ros2 CLI errors with !rclpy.ok(), run: ./scripts/reset_ros_daemon.sh"
