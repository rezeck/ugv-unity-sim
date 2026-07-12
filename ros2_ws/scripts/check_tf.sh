#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."

if ! docker ps --format '{{.Names}}' | grep -q '^ugv_ros_bridge$'; then
  echo "Bridge not running. Start with: ./scripts/up.sh" >&2
  exit 1
fi

"$(dirname "$0")/reset_ros_daemon.sh" >/dev/null

docker exec ugv_ros_bridge bash -c 'source /opt/ros/humble/setup.bash && source /ros2_ws/install/setup.bash && \
echo "=== TF DYNAMIC (frames) ===" && \
(timeout 4 ros2 topic echo /tf --once 2>/dev/null | grep -E "frame_id:|child_frame_id:" || echo "no /tf yet - is Unity in Play?") && \
echo && echo "=== TF RATE ===" && \
(timeout 3 ros2 topic hz /tf 2>/dev/null | tail -1 || echo "no data") && \
echo && echo "=== TF ECHO odom->base_link ===" && \
timeout 6 ros2 run tf2_ros tf2_echo odom base_link --ros-args -p use_sim_time:=true 2>&1 | grep -E "Translation|At time|does not exist|Waiting" | head -6'
