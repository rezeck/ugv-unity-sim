#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."

if [[ -z "${DISPLAY:-}" ]]; then
  echo "DISPLAY is not set. A graphical session is required." >&2
  exit 1
fi

if ! docker ps --format '{{.Names}}' | grep -q '^ugv_ros_bridge$'; then
  echo "Bridge not running. Start with: ./scripts/up.sh" >&2
  exit 1
fi

topic="${1:-/camera/image_raw}"
xhost +local:docker >/dev/null 2>&1 || true

echo "Opening image viewer for: ${topic}"

docker exec \
  -e DISPLAY="${DISPLAY:-:0}" \
  -e QT_X11_NO_MITSHM=1 \
  -e ROS_USE_SIM_TIME=true \
  -e FASTRTPS_DEFAULT_PROFILES_FILE=/ros2_ws/fastdds_no_shm.xml \
  ugv_ros_bridge bash -lc "source /opt/ros/humble/setup.bash && \
    ros2 run rqt_image_view rqt_image_view ${topic} --ros-args -p use_sim_time:=true"
