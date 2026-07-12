#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."

if [[ ! -f .env ]]; then
  cp .env.example .env
fi

if [[ -z "${DISPLAY:-}" ]]; then
  echo "DISPLAY is not set. RViz needs a graphical session." >&2
  exit 1
fi

if ! docker ps --format '{{.Names}}' | grep -q '^ugv_ros_bridge$'; then
  echo "Bridge not running. Start with: ./scripts/up.sh" >&2
  exit 1
fi

xhost +local:docker >/dev/null 2>&1 || true

# RViz must run in the same container as the bridge (DDS shared-memory
# does not deliver Unity topics across separate containers).
docker ps -aq --filter "name=ros_rviz-run" | xargs -r docker rm -f >/dev/null 2>&1 || true
docker rm -f ugv_ros_rviz >/dev/null 2>&1 || true

config="$(pwd)/rviz/ugv_sim.rviz"
echo "Opening RViz2 in bridge container"
echo "Config: ${config}"
echo "Requires: Unity in Play (ROS2, 127.0.0.1:10000)"

docker exec \
  -e DISPLAY="${DISPLAY:-:0}" \
  -e QT_X11_NO_MITSHM=1 \
  -e ROS_USE_SIM_TIME=true \
  -e RVIZ_CONFIG=/ros2_ws/rviz/ugv_sim.rviz \
  -e FASTRTPS_DEFAULT_PROFILES_FILE=/ros2_ws/fastdds_no_shm.xml \
  ugv_ros_bridge /entrypoint.sh rviz
