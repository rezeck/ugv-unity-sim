#!/usr/bin/env bash
# Reset the ROS 2 CLI daemon inside the bridge container.
# The daemon can get corrupted after many Unity reconnects / docker exec calls.

set -euo pipefail

cd "$(dirname "$0")/.."

if ! docker ps --format '{{.Names}}' | grep -q '^ugv_ros_bridge$'; then
  echo "Bridge not running. Start with: ./scripts/up.sh" >&2
  exit 1
fi

docker exec ugv_ros_bridge bash -c 'source /opt/ros/humble/setup.bash && \
  ros2 daemon stop >/dev/null 2>&1 || true; \
  ros2 daemon start >/dev/null 2>&1 || true; \
  sleep 0.5; \
  echo "ROS 2 daemon reset OK"'
