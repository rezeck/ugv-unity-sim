#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."

if ! docker ps --format '{{.Names}}' | grep -q '^ugv_ros_bridge$'; then
  echo "Bridge not running. Start with: ./scripts/up.sh" >&2
  exit 1
fi

"$(dirname "$0")/reset_ros_daemon.sh" >/dev/null

docker exec ugv_ros_bridge bash -c 'source /opt/ros/humble/setup.bash && source /ros2_ws/install/setup.bash && \
echo "=== TOPICS ===" && ros2 topic list | grep -E "camera|clock|lidar|tf" && \
echo && echo "=== RATES (3s) ===" && \
for t in /clock /camera/image_raw /camera/depth/image_raw /lidar/points /tf; do \
  printf "%s: " "$t"; timeout 3 ros2 topic hz "$t" 2>/dev/null | tail -1 || echo "no data"; \
done && \
echo && echo "=== TF FRAMES ===" && \
(timeout 4 ros2 topic echo /tf --once 2>/dev/null | grep child_frame_id || echo "no /tf - Unity in Play?") && \
echo && echo "=== DEPTH STATS ===" && \
timeout 4 python3 - <<'PY' 2>/dev/null || echo "depth check failed"
import rclpy
from rclpy.node import Node
from rclpy.parameter import Parameter
from sensor_msgs.msg import Image
import numpy as np

rclpy.init()
node = Node("depth_check")
node.set_parameters([Parameter("use_sim_time", Parameter.Type.BOOL, True)])
msg = None

def cb(m):
    global msg
    msg = m

node.create_subscription(Image, "/camera/depth/image_raw", cb, 10)
for _ in range(50):
    rclpy.spin_once(node, timeout_sec=0.1)
    if msg:
        break

if msg:
    arr = np.frombuffer(msg.data, dtype=np.float32).reshape(msg.height, msg.width)
    u = len(np.unique(np.round(arr, 2)))
    print(f"unique_values~={u} min={arr.min():.2f}m max={arr.max():.2f}m mean={arr.mean():.2f}m")
else:
    print("no depth frame")
node.destroy_node(); rclpy.shutdown()
PY
echo && echo "=== RGB SAMPLE ===" && \
timeout 4 ros2 topic echo /camera/image_raw --once 2>/dev/null | grep -E "encoding|width|height|frame_id|sec:" | head -6'
