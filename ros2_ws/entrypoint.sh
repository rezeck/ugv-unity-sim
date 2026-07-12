#!/usr/bin/env bash
set -eo pipefail

export AMENT_TRACE_SETUP_FILES="${AMENT_TRACE_SETUP_FILES:-}"

source /opt/ros/humble/setup.bash

if [[ -f /ros2_ws/install/setup.bash ]]; then
  source /ros2_ws/install/setup.bash
fi

case "${1:-bridge}" in
  bridge)
    exec ros2 launch ugv_bringup bridge.launch.py \
      ros_ip:=${ROS_IP:-0.0.0.0} \
      ros_port:=${ROS_TCP_PORT:-10000}
    ;;
  record)
    shift || true
    exec ros2 launch ugv_bringup record.launch.py "$@"
    ;;
  rviz)
    sim_time="${ROS_USE_SIM_TIME:-true}"
    exec rviz2 -d "${RVIZ_CONFIG:-/ros2_ws/rviz/ugv_sim.rviz}" --ros-args -p use_sim_time:="${sim_time}"
    ;;
  bash)
    exec bash
    ;;
  *)
    exec "$@"
    ;;
esac
